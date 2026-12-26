using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Volumetra.Models.Ifc;

internal enum IfcRejection
{
    NotIfc,
    UnsupportedSchema,
    Malformed,
    Truncated,
    TooLarge,
}

/// <param name="Hash">SHA-256 do conteúdo descompactado, em hexadecimal.</param>
/// <param name="Line">Linha do problema, quando ele tem um lugar.</param>
internal sealed record IfcInspection(
    IfcRejection? Rejection,
    string Hash = "",
    long Size = 0,
    string Schema = "",
    int? Line = null);

/// <summary>
/// Confere o arquivo antes de aceitá-lo, numa passada só e sem guardar o conteúdo. A gramática
/// importa porque o xBIM não avisa de tudo: um parêntese sem fechar pode engolir o resto do arquivo.
/// </summary>
internal static partial class IfcInspector
{
    private const int HeaderBytes = 64 * 1024;
    private const int TailBytes = 256;

    public static async Task<IfcInspection> InspectAsync(Stream ifc, long maxBytes, CancellationToken cancellation)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var header = new MemoryStream();
        var tail = Array.Empty<byte>();
        var grammar = new Grammar();
        var size = 0L;
        var buffer = ArrayPool<byte>.Shared.Rent(81920);
        try
        {
            int read;
            while ((read = await ifc.ReadAsync(buffer, cancellation)) > 0)
            {
                size += read;
                if (size > maxBytes)
                {
                    return new(IfcRejection.TooLarge);
                }

                var chunk = buffer.AsMemory(0, read);
                hash.AppendData(chunk.Span);
                if (header.Length < HeaderBytes)
                {
                    header.Write(chunk.Span[..(int)Math.Min(read, HeaderBytes - header.Length)]);
                }

                tail = read >= TailBytes
                    ? chunk[^TailBytes..].ToArray()
                    : [.. tail.TakeLast(TailBytes - read), .. chunk.Span];

                if (!grammar.Accept(chunk.Span))
                {
                    return new(ReadHeader(header).Rejection ?? IfcRejection.Malformed, Line: grammar.Line);
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        var (rejection, schema) = ReadHeader(header);
        if (rejection is not null)
        {
            return new(rejection);
        }

        return grammar.InsideStatement || !Encoding.Latin1.GetString(tail).TrimEnd().EndsWith("END-ISO-10303-21;", StringComparison.Ordinal)
            ? new(IfcRejection.Truncated)
            : new(null, Convert.ToHexStringLower(hash.GetHashAndReset()), size, schema);
    }

    private static (IfcRejection? Rejection, string Schema) ReadHeader(MemoryStream header)
    {
        var text = Encoding.Latin1.GetString(header.GetBuffer(), 0, (int)header.Length);
        if (!Start().IsMatch(text))
        {
            return (IfcRejection.NotIfc, "");
        }

        var schema = Schema().Match(text).Groups[1].Value;
        return (IfcElementReader.Supports(schema) ? null : IfcRejection.UnsupportedSchema, schema);
    }

    // "\u00EF\u00BB\u00BF" é o BOM do UTF-8 lido como Latin1.
    [GeneratedRegex(@"\A(?:\u00EF\u00BB\u00BF)?\s*ISO-10303-21\s*;")]
    private static partial Regex Start();

    [GeneratedRegex(@"FILE_SCHEMA\s*\(\s*\(\s*'([^']*)'", RegexOptions.IgnoreCase)]
    private static partial Regex Schema();

    /// <summary>Aspas, comentários e parênteses do STEP. Todo ";" precisa encontrar os parênteses fechados.</summary>
    private struct Grammar()
    {
        private enum Inside { Statement, Text, Comment }

        private Inside _inside;
        private byte _previous;
        private int _depth;

        public int Line { get; private set; } = 1;

        public readonly bool InsideStatement => _depth != 0 || _inside != Inside.Statement;

        public bool Accept(ReadOnlySpan<byte> bytes)
        {
            foreach (var current in bytes)
            {
                if (current == '\n')
                {
                    Line++;
                }

                switch (_inside)
                {
                    case Inside.Text:
                        // A aspa dobrada ('') sai e volta ao texto em seguida, o que dá no mesmo.
                        if (current == '\'')
                        {
                            _inside = Inside.Statement;
                        }

                        break;
                    case Inside.Comment:
                        if (current == '/' && _previous == '*')
                        {
                            _inside = Inside.Statement;
                        }

                        break;
                    default:
                        switch (current)
                        {
                            case (byte)'\'':
                                _inside = Inside.Text;
                                break;
                            case (byte)'*' when _previous == '/':
                                _inside = Inside.Comment;
                                _previous = 0; // "/*/" abre o comentário, mas não o fecha
                                continue;
                            case (byte)'(':
                                _depth++;
                                break;
                            case (byte)')' when --_depth < 0:
                            case (byte)';' when _depth != 0:
                                return false;
                        }

                        break;
                }

                _previous = current;
            }

            return true;
        }
    }
}

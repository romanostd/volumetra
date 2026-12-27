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

internal sealed record IfcInspection(
    IfcRejection? Rejection,
    string Hash = "",
    long Size = 0,
    string Schema = "",
    int? Line = null);

internal static partial class IfcInspector
{
    private const int HeaderBytes = 64 * 1024;
    private const int TailBytes = 256;
    private const string Utf8BomReadAsLatin1 = @"(?:\u00EF\u00BB\u00BF)";
    private const string FileEnd = "END-ISO-10303-21;";

    public static async Task<IfcInspection> InspectAsync(Stream ifc, long maxBytes, CancellationToken cancellation)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var header = new MemoryStream();
        var tail = Array.Empty<byte>();
        var grammar = new StepGrammar();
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

        return grammar.InsideStatement || !Encoding.Latin1.GetString(tail).TrimEnd().EndsWith(FileEnd, StringComparison.Ordinal)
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

    [GeneratedRegex(@"\A" + Utf8BomReadAsLatin1 + @"?\s*ISO-10303-21\s*;")]
    private static partial Regex Start();

    [GeneratedRegex(@"FILE_SCHEMA\s*\(\s*\(\s*'([^']*)'", RegexOptions.IgnoreCase)]
    private static partial Regex Schema();
}

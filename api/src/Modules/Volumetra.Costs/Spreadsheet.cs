using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Volumetra.Costs;

internal readonly record struct Cell(string Text, string? Formula);

internal sealed class Spreadsheet(ZipArchive archive)
{
    private const long LargestPart = 120_000_000;
    private const int MostStrings = 200_000;

    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Links = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    private readonly Lazy<List<string>> _strings = new(() => ReadStrings(Part(archive, "xl/sharedStrings.xml")));

    public bool HasSheet(string name) => FindSheet(name) is not null;

    public IEnumerable<Dictionary<string, Cell>> Rows(string sheet, IReadOnlySet<string> onlyColumns)
    {
        var path = FindSheet(sheet) ?? throw new InvalidDataException($"A planilha não tem a aba {sheet}.");
        using var reader = XmlReader.Create(Open(Part(archive, path)));
        while (reader.ReadToFollowing("row", Main))
        {
            var row = new Dictionary<string, Cell>(StringComparer.Ordinal);
            using var cells = reader.ReadSubtree();
            while (cells.ReadToFollowing("c", Main))
            {
                var column = (cells.GetAttribute("r") ?? "").TrimEnd("0123456789".ToCharArray());
                if ((onlyColumns.Count == 0 || onlyColumns.Contains(column)) && ReadCell(cells) is { } cell)
                {
                    row[column] = cell;
                }
            }

            yield return row;
        }
    }

    public static Stream Open(ZipArchiveEntry part) => part.Length <= LargestPart
        ? part.Open()
        : throw new InvalidDataException($"{part.FullName} é grande demais.");

    private Cell? ReadCell(XmlReader cells)
    {
        var isShared = cells.GetAttribute("t") == "s";
        string? value = null;
        string? formula = null;
        using var cell = cells.ReadSubtree();
        cell.Read();
        cell.Read();
        while (!cell.EOF)
        {
            if (cell.NodeType == XmlNodeType.Element && cell.LocalName == "v")
            {
                value = cell.ReadElementContentAsString();
            }
            else if (cell.NodeType == XmlNodeType.Element && cell.LocalName == "f")
            {
                formula = cell.ReadElementContentAsString();
            }
            else
            {
                cell.Read();
            }
        }

        return value is null ? null : new(isShared ? Shared(value) : value, formula);
    }

    private string Shared(string value) =>
        int.Parse(value, CultureInfo.InvariantCulture) is var index && index >= 0 && index < _strings.Value.Count
            ? _strings.Value[index]
            : throw new InvalidDataException("A planilha aponta para um texto que não existe.");

    private string? FindSheet(string name)
    {
        string? id = null;
        using (var reader = XmlReader.Create(Open(Part(archive, "xl/workbook.xml"))))
        {
            while (id is null && reader.ReadToFollowing("sheet", Main))
            {
                id = reader.GetAttribute("name") == name ? reader.GetAttribute("id", Links) : null;
            }
        }

        using var links = XmlReader.Create(Open(Part(archive, "xl/_rels/workbook.xml.rels")));
        while (id is not null && links.ReadToFollowing("Relationship"))
        {
            if (links.GetAttribute("Id") == id && links.GetAttribute("Target") is { } target)
            {
                return target.StartsWith('/') ? target[1..] : $"xl/{target}";
            }
        }

        return null;
    }

    private static List<string> ReadStrings(ZipArchiveEntry part)
    {
        var strings = new List<string>();
        using var reader = XmlReader.Create(Open(part));
        while (reader.ReadToFollowing("si", Main))
        {
            var text = new StringBuilder();
            using var item = reader.ReadSubtree();
            while (item.Read())
            {
                if (item.NodeType is XmlNodeType.Text or XmlNodeType.SignificantWhitespace)
                {
                    text.Append(item.Value);
                }
            }

            strings.Add(text.ToString().Trim());
            if (strings.Count > MostStrings)
            {
                throw new InvalidDataException("A planilha tem textos demais.");
            }
        }

        return strings;
    }

    private static ZipArchiveEntry Part(ZipArchive archive, string name) =>
        archive.GetEntry(name) ?? throw new InvalidDataException($"Falta {name} na planilha.");
}

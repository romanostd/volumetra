using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml;

namespace Volumetra.Costs;

[JsonConverter(typeof(JsonStringEnumConverter<SinapiBasis>))]
public enum SinapiBasis
{
    WithoutRelief,

    WithRelief,

    WithoutCharges,
}

internal static partial class SinapiWorkbook
{
    public const string Page = "https://www.caixa.gov.br/sinapi";

    private const long LargestPart = 60_000_000;
    private const int MostStrings = 200_000;
    private const int MostCompositions = 50_000;

    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Links = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static ReferenceFile Read(Stream file, string state, SinapiBasis basis)
    {
        if (file.Length < 22)
        {
            throw new InvalidDataException("O arquivo não é um .zip.");
        }

        try
        {
            using var outer = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: true);
            if (outer.GetEntry("xl/workbook.xml") is not null)
            {
                return Read(outer, state, basis);
            }

            var workbook = outer.Entries.FirstOrDefault(entry =>
                entry.Name.StartsWith("SINAPI_Refer", StringComparison.OrdinalIgnoreCase)
                && entry.Name.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidDataException("O arquivo não traz a planilha SINAPI_Referência.");
            using var content = new MemoryStream();
            using (var part = Open(workbook))
            {
                part.CopyTo(content);
            }

            using var inner = new ZipArchive(content, ZipArchiveMode.Read);
            return Read(inner, state, basis);
        }
        catch (Exception exception) when (exception is XmlException or FormatException or OverflowException)
        {
            throw new InvalidDataException("A planilha está malformada.", exception);
        }
    }

    private static ReferenceFile Read(ZipArchive workbook, string state, SinapiBasis basis)
    {
        var (sheet, slug, description) = basis switch
        {
            SinapiBasis.WithoutRelief => ("CSD", "sem-desoneracao", "encargos sociais sem desoneração"),
            SinapiBasis.WithRelief => ("CCD", "com-desoneracao", "encargos sociais com desoneração"),
            SinapiBasis.WithoutCharges => ("CSE", "sem-encargos", "sem encargos sociais"),
            _ => throw new ArgumentOutOfRangeException(nameof(basis), basis, null),
        };
        var strings = ReadStrings(Part(workbook, "xl/sharedStrings.xml"));
        string? month = null;
        string? issued = null;
        string? costColumn = null;
        Dictionary<string, Cell>? previous = null;
        var isTable = false;
        var compositions = new List<Composition>();
        foreach (var row in ReadRows(Part(workbook, SheetPath(workbook, sheet)), strings))
        {
            if (isTable)
            {
                if (ReadComposition(row, costColumn!) is { } composition)
                {
                    compositions.Add(composition);
                }
            }
            else if (Text(row, "A") == "Grupo")
            {
                costColumn = previous?.FirstOrDefault(cell => cell.Value.Text == state).Key
                    ?? throw new InvalidDataException($"A planilha não traz a UF {state}.");
                if (!Text(row, "B").StartsWith("Código", StringComparison.Ordinal)
                    || Text(row, "C") != "Descrição" || Text(row, "D") != "Unidade" || Text(row, costColumn) != "Custo (R$)")
                {
                    throw new InvalidDataException("As colunas da planilha mudaram.");
                }

                isTable = true;
            }
            else if (Text(row, "A").StartsWith("Mês de Refer", StringComparison.Ordinal))
            {
                month = Text(row, "B");
            }
            else if (Text(row, "A").StartsWith("Data de emiss", StringComparison.Ordinal))
            {
                issued = Text(row, "B");
            }

            previous = row;
            if (compositions.Count > MostCompositions)
            {
                throw new InvalidDataException("A planilha tem linhas demais.");
            }
        }

        if (compositions.Count == 0 || compositions.DistinctBy(composition => composition.Code).Count() != compositions.Count
            || !DateOnly.TryParseExact(month, "MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw new InvalidDataException("A planilha não tem a tabela de custos esperada.");
        }

        var yearMonth = date.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        return new(
            new(
                $"sinapi-{state.ToLowerInvariant()}-{yearMonth}-{slug}",
                "SINAPI",
                state,
                yearMonth,
                description,
                issued is null ? "Fonte: CAIXA, SINAPI" : $"Fonte: CAIXA, SINAPI, emitido em {issued}",
                Page,
                false),
            compositions);
    }

    private static Composition? ReadComposition(Dictionary<string, Cell> row, string costColumn)
    {
        if (Text(row, "C") is not { Length: > 0 } description || !row.TryGetValue("B", out var code))
        {
            return null;
        }

        var number = code.Formula is { } formula && LastArgument().Match(formula) is { Success: true } match
            ? match.Groups[1].Value
            : code.Text;
        var cost = row.TryGetValue(costColumn, out var cell) && cell.Text.Length > 0
            ? decimal.Round(
                decimal.Parse(cell.Text, NumberStyles.Float, CultureInfo.InvariantCulture), 2, MidpointRounding.AwayFromZero)
            : 0;
        return new(number, description, Unit(Text(row, "D")), cost > 0 ? cost : null);
    }

    private static string Unit(string unit) => unit switch
    {
        "M" => "m",
        "M2" => "m²",
        "M3" => "m³",
        "KG" => "kg",
        "UN" => "un",
        _ => unit,
    };

    private static string SheetPath(ZipArchive workbook, string name)
    {
        string? id = null;
        using (var reader = XmlReader.Create(Open(Part(workbook, "xl/workbook.xml"))))
        {
            while (id is null && reader.ReadToFollowing("sheet", Main))
            {
                id = reader.GetAttribute("name") == name ? reader.GetAttribute("id", Links) : null;
            }
        }

        using var links = XmlReader.Create(Open(Part(workbook, "xl/_rels/workbook.xml.rels")));
        while (id is not null && links.ReadToFollowing("Relationship"))
        {
            if (links.GetAttribute("Id") == id && links.GetAttribute("Target") is { } target)
            {
                return target.StartsWith('/') ? target[1..] : $"xl/{target}";
            }
        }

        throw new InvalidDataException($"A planilha não tem a aba {name}.");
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

    private static IEnumerable<Dictionary<string, Cell>> ReadRows(ZipArchiveEntry part, List<string> strings)
    {
        using var reader = XmlReader.Create(Open(part));
        while (reader.ReadToFollowing("row", Main))
        {
            var row = new Dictionary<string, Cell>(StringComparer.Ordinal);
            using var cells = reader.ReadSubtree();
            while (cells.ReadToFollowing("c", Main))
            {
                var column = (cells.GetAttribute("r") ?? "").TrimEnd("0123456789".ToCharArray());
                var type = cells.GetAttribute("t");
                string? value = null;
                string? formula = null;
                using var cell = cells.ReadSubtree();
                cell.Read();
                cell.Read();
                while (!cell.EOF)
                {
                    if (cell.NodeType == XmlNodeType.Element && cell.LocalName is "v" or "f")
                    {
                        if (cell.LocalName == "v")
                        {
                            value = cell.ReadElementContentAsString();
                        }
                        else
                        {
                            formula = cell.ReadElementContentAsString();
                        }
                    }
                    else
                    {
                        cell.Read();
                    }
                }

                if (value is not null)
                {
                    row[column] = new(type == "s" ? Shared(strings, value) : value, formula);
                }
            }

            yield return row;
        }
    }

    private static string Shared(List<string> strings, string value) =>
        int.Parse(value, CultureInfo.InvariantCulture) is var index && index >= 0 && index < strings.Count
            ? strings[index]
            : throw new InvalidDataException("A planilha aponta para um texto que não existe.");

    private static string Text(Dictionary<string, Cell> row, string column) => row.GetValueOrDefault(column).Text ?? "";

    private static ZipArchiveEntry Part(ZipArchive workbook, string name) =>
        workbook.GetEntry(name) ?? throw new InvalidDataException($"Falta {name} na planilha.");

    private static Stream Open(ZipArchiveEntry part) => part.Length <= LargestPart
        ? part.Open()
        : throw new InvalidDataException($"{part.FullName} é grande demais.");

    [GeneratedRegex(@"[,;]\s*""?(\d+)""?\s*\)$")]
    private static partial Regex LastArgument();

    private readonly record struct Cell(string Text, string? Formula);
}

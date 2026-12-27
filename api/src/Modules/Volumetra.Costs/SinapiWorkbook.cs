using System.Globalization;
using System.IO.Compression;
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

    private const int MostCompositions = 50_000;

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
                return Read(new Spreadsheet(outer), state, basis);
            }

            var workbook = outer.Entries.FirstOrDefault(entry =>
                entry.Name.StartsWith("SINAPI_Refer", StringComparison.OrdinalIgnoreCase)
                && entry.Name.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidDataException("O arquivo não traz a planilha SINAPI_Referência.");
            using var content = new MemoryStream();
            using (var part = Spreadsheet.Open(workbook))
            {
                part.CopyTo(content);
            }

            using var inner = new ZipArchive(content, ZipArchiveMode.Read);
            return Read(new Spreadsheet(inner), state, basis);
        }
        catch (Exception exception) when (exception is XmlException or FormatException or OverflowException)
        {
            throw new InvalidDataException("A planilha está malformada.", exception);
        }
    }

    private static ReferenceFile Read(Spreadsheet workbook, string state, SinapiBasis basis)
    {
        var (costs, inputs, slug, description) = basis switch
        {
            SinapiBasis.WithoutRelief => ("CSD", "ISD", "sem-desoneracao", "encargos sociais sem desoneração"),
            SinapiBasis.WithRelief => ("CCD", "ICD", "com-desoneracao", "encargos sociais com desoneração"),
            SinapiBasis.WithoutCharges => ("CSE", "ISE", "sem-encargos", "sem encargos sociais"),
            _ => throw new ArgumentOutOfRangeException(nameof(basis), basis, null),
        };
        string? month = null;
        string? issued = null;
        string? costColumn = null;
        Dictionary<string, Cell>? previous = null;
        var isTable = false;
        var columns = new HashSet<string>(StringComparer.Ordinal);
        var compositions = new List<Composition>();
        foreach (var row in workbook.Rows(costs, columns))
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
                columns.UnionWith(["B", "C", "D", costColumn]);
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
            compositions,
            SinapiBreakdown.Read(workbook, inputs));
    }

    private static Composition? ReadComposition(Dictionary<string, Cell> row, string costColumn)
    {
        if (Text(row, "C") is not { Length: > 0 } description || !row.TryGetValue("B", out var code))
        {
            return null;
        }

        var cost = row.TryGetValue(costColumn, out var cell) && cell.Text.Length > 0
            ? decimal.Round(
                decimal.Parse(cell.Text, NumberStyles.Float, CultureInfo.InvariantCulture), 2, MidpointRounding.AwayFromZero)
            : 0;
        return new(Code(code), description, Unit(Text(row, "D")), cost > 0 ? cost : null);
    }

    public static string Code(Cell cell) =>
        cell.Formula is { } formula && LastArgument().Match(formula) is { Success: true } match ? match.Groups[1].Value : cell.Text;

    public static string Unit(string unit) => unit switch
    {
        "M" => "m",
        "M2" => "m²",
        "M3" => "m³",
        "KG" => "kg",
        "UN" => "un",
        _ => unit,
    };

    public static string Text(Dictionary<string, Cell> row, string column) => row.GetValueOrDefault(column).Text ?? "";

    [GeneratedRegex(@"[,;]\s*""?(\d+)""?\s*\)$")]
    private static partial Regex LastArgument();
}

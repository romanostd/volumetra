using System.Globalization;

namespace Volumetra.Costs;

internal static class SinapiBreakdown
{
    private const string Sheet = "Analítico";
    private const int MostParts = 500_000;

    private static readonly string[] PartHeaders =
        ["Código da Composição", "Tipo Item", "Código do Item", "Descrição", "Unidade", "Coeficiente"];

    private static readonly string[] InputHeaders = ["Classificação", "Código do Insumo"];

    public static Breakdown? Read(Spreadsheet workbook, string inputsSheet)
    {
        if (!workbook.HasSheet(Sheet) || !workbook.HasSheet(inputsSheet))
        {
            return null;
        }

        var kinds = Table(workbook, inputsSheet, InputHeaders)
            .Where(row => row[1].Text.Length > 0)
            .GroupBy(row => SinapiWorkbook.Code(row[1]), row => Kind(row[0].Text), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var inputs = new Dictionary<string, Input>(StringComparer.Ordinal);
        var parts = new Dictionary<string, List<CompositionPart>>(StringComparer.Ordinal);
        var composition = "";
        var count = 0;
        foreach (var row in Table(workbook, Sheet, PartHeaders))
        {
            composition = row[0].Text.Length > 0 ? SinapiWorkbook.Code(row[0]) : composition;
            var type = row[1].Text;
            if (type.Length == 0 || composition.Length == 0)
            {
                continue;
            }

            if (++count > MostParts
                || !decimal.TryParse(row[5].Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var coefficient))
            {
                return null;
            }

            var code = SinapiWorkbook.Code(row[2]);
            var isComposition = type.StartsWith("COMP", StringComparison.OrdinalIgnoreCase);
            if (!isComposition)
            {
                inputs.TryAdd(code, new(
                    code, row[3].Text, SinapiWorkbook.Unit(row[4].Text), kinds.GetValueOrDefault(code, InputKind.Unclassified)));
            }

            if (!parts.TryGetValue(composition, out var list))
            {
                parts[composition] = list = [];
            }

            list.Add(new(code, coefficient, isComposition));
        }

        return parts.Count == 0
            ? null
            : new([.. inputs.Values], parts.ToDictionary(
                pair => pair.Key, pair => (IReadOnlyList<CompositionPart>)pair.Value, StringComparer.Ordinal));
    }

    private static IEnumerable<Cell[]> Table(Spreadsheet workbook, string sheet, string[] headers)
    {
        string[]? columns = null;
        var wanted = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in workbook.Rows(sheet, wanted))
        {
            if (columns is null)
            {
                columns = FindColumns(row, headers);
                wanted.UnionWith(columns ?? []);
                continue;
            }

            yield return [.. columns.Select(column => new Cell(SinapiWorkbook.Text(row, column), row.GetValueOrDefault(column).Formula))];
        }
    }

    private static string[]? FindColumns(Dictionary<string, Cell> row, string[] headers)
    {
        var columns = headers
            .Select(header => row.FirstOrDefault(cell => Words(cell.Value.Text).StartsWith(header, StringComparison.OrdinalIgnoreCase)).Key)
            .ToArray();
        return columns.All(column => column is not null) ? columns : null;
    }

    private static string Words(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static InputKind Kind(string classification) => classification.ToUpperInvariant() switch
    {
        "MATERIAL" => InputKind.Material,
        "MAO DE OBRA" or "MÃO DE OBRA" => InputKind.Labor,
        var text when text.StartsWith("EQUIPAMENTO", StringComparison.Ordinal) => InputKind.Equipment,
        _ => InputKind.Other,
    };
}

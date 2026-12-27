using System.Text.RegularExpressions;

namespace Volumetra.Costs;

internal static partial class SinapiCells
{
    public static string Text(Dictionary<string, Cell> row, string column) => row.GetValueOrDefault(column).Text ?? "";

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

    [GeneratedRegex(@"[,;]\s*""?(\d+)""?\s*\)$")]
    private static partial Regex LastArgument();
}

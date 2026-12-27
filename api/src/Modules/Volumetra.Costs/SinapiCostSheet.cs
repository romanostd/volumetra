using System.Globalization;

namespace Volumetra.Costs;

internal sealed class SinapiCostSheet
{
    private const int MostServices = 50_000;
    private const string CostHeader = "Custo (R$)";

    private readonly List<SinapiService> _services = [];
    private readonly Dictionary<string, List<decimal?>> _costs = new(StringComparer.Ordinal);

    private SinapiCostSheet()
    {
    }

    public string Month { get; private set; } = "";

    public string? Issued { get; private set; }

    public IReadOnlyList<SinapiService> Services => _services;

    public IEnumerable<string> States => _costs.Keys;

    public IReadOnlyList<decimal?> CostsIn(string state) => _costs[state];

    public static SinapiCostSheet Read(Spreadsheet workbook, SinapiBasis basis, string? onlyState = null)
    {
        var sheet = new SinapiCostSheet();
        var columns = new HashSet<string>(StringComparer.Ordinal);
        Dictionary<string, string>? states = null;
        Dictionary<string, Cell>? previous = null;
        foreach (var row in workbook.Rows(NameOf(basis), columns))
        {
            if (states is not null)
            {
                sheet.AddService(row, states);
            }
            else if (SinapiCells.Text(row, "A") == "Grupo")
            {
                states = StateColumns(row, previous, onlyState);
                columns.UnionWith(["B", "C", "D", .. states.Values]);
            }
            else
            {
                sheet.ReadTitle(row);
            }

            previous = row;
        }

        return sheet._services.Count > 0
            && sheet._services.DistinctBy(service => service.Code).Count() == sheet._services.Count
            && sheet.Month.Length > 0
                ? sheet
                : throw new InvalidDataException("A planilha não tem a tabela de custos esperada.");
    }

    public static string InputsSheetOf(SinapiBasis basis) => $"I{NameOf(basis)[1..]}";

    private static string NameOf(SinapiBasis basis) => basis switch
    {
        SinapiBasis.WithoutRelief => "CSD",
        SinapiBasis.WithRelief => "CCD",
        SinapiBasis.WithoutCharges => "CSE",
        _ => throw new ArgumentOutOfRangeException(nameof(basis), basis, null),
    };

    private static Dictionary<string, string> StateColumns(
        Dictionary<string, Cell> headers, Dictionary<string, Cell>? above, string? onlyState)
    {
        if (!SinapiCells.Text(headers, "B").StartsWith("Código", StringComparison.Ordinal)
            || SinapiCells.Text(headers, "C") != "Descrição"
            || SinapiCells.Text(headers, "D") != "Unidade")
        {
            throw new InvalidDataException("As colunas da planilha mudaram.");
        }

        var states = (above ?? [])
            .Where(cell => cell.Value.Text is { Length: 2 } state && (onlyState is null || state == onlyState))
            .ToDictionary(cell => cell.Value.Text, cell => cell.Key, StringComparer.Ordinal);
        if (states.Count == 0)
        {
            throw new InvalidDataException($"A planilha não traz a UF {onlyState}.");
        }

        return states.Values.All(column => SinapiCells.Text(headers, column) == CostHeader)
            ? states
            : throw new InvalidDataException("As colunas da planilha mudaram.");
    }

    private void ReadTitle(Dictionary<string, Cell> row)
    {
        var label = SinapiCells.Text(row, "A");
        if (label.StartsWith("Mês de Refer", StringComparison.Ordinal))
        {
            Month = DateOnly.TryParseExact(
                SinapiCells.Text(row, "B"), "MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                    ? SinapiReference.MonthOf(date)
                    : throw new InvalidDataException("A planilha não diz o mês de referência.");
        }
        else if (label.StartsWith("Data de emiss", StringComparison.Ordinal))
        {
            Issued = SinapiCells.Text(row, "B");
        }
    }

    private void AddService(Dictionary<string, Cell> row, Dictionary<string, string> states)
    {
        if (SinapiCells.Text(row, "C") is not { Length: > 0 } description || !row.TryGetValue("B", out var code))
        {
            return;
        }

        _services.Add(new(SinapiCells.Code(code), description, SinapiCells.Unit(SinapiCells.Text(row, "D"))));
        if (_services.Count > MostServices)
        {
            throw new InvalidDataException("A planilha tem linhas demais.");
        }

        foreach (var (state, column) in states)
        {
            if (!_costs.TryGetValue(state, out var costs))
            {
                _costs[state] = costs = [];
            }

            costs.Add(Cost(SinapiCells.Text(row, column)));
        }
    }

    private static decimal? Cost(string text)
    {
        var cost = text.Length == 0
            ? 0
            : decimal.Round(
                decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture), 2, MidpointRounding.AwayFromZero);
        return cost > 0 ? cost : null;
    }
}

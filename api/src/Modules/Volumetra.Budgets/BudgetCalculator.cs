using Volumetra.Costs;
using Volumetra.Takeoff;

namespace Volumetra.Budgets;

public static class BudgetCalculator
{
    public const string Count = "Count";

    private const double Largest = 1e12;

    public static Budget Calculate(ModelTakeoff takeoff, PriceTable prices, IEnumerable<BudgetChoice> choices)
    {
        var elements = takeoff.Elements.ToDictionary(element => element.GlobalId, StringComparer.Ordinal);
        var lines = takeoff.Lines.ToDictionary(line => line.ElementIds[0], StringComparer.Ordinal);
        var items = choices
            .Where(choice => lines.ContainsKey(choice.Line))
            .Select(choice => Price(
                choice, lines[choice.Line], elements, prices.Find(choice.Composition), prices.InputsOf(choice.Composition)))
            .ToList();
        return new(
            prices.Reference,
            items,
            items.Sum(item => item.Total ?? 0),
            items.SelectMany(item => item.ElementCosts.Keys).Distinct(StringComparer.Ordinal).Count(),
            takeoff.Elements.Count(element => !element.MeasuredInParts));
    }

    public static IEnumerable<string> MeasuresFor(TakeoffLine line, string unit) =>
        unit == "un" ? [Count] : line.Totals.Where(total => total.Unit == unit).Select(total => total.Name);

    private static BudgetItem Price(
        BudgetChoice choice,
        TakeoffLine line,
        Dictionary<string, TakeoffElement> elements,
        Composition? composition,
        IReadOnlyList<InputPerUnit>? inputs)
    {
        var measured = Measured(choice.Measure, line, elements);
        var sum = choice.Measure == Count
            ? line.ElementIds.Count
            : line.Totals.FirstOrDefault(total => total.Name == choice.Measure)?.Value;
        var isInRange = sum is null or <= Largest;
        decimal? quantity = sum is { } value && isInRange ? Round((decimal)value * choice.Factor) : null;
        CostIssue? issue = composition switch
        {
            null => CostIssue.NotInReference,
            _ when sum is null => CostIssue.NoQuantity,
            _ when !isInRange => CostIssue.OutOfRange,
            { UnitCost: null } => CostIssue.NoPrice,
            _ => null,
        };

        return new(
            choice.Line,
            choice.Composition,
            composition?.Description,
            composition?.Unit,
            composition?.UnitCost,
            choice.Measure,
            choice.Factor,
            quantity,
            issue is null ? Round(quantity!.Value * composition!.UnitCost!.Value) : null,
            issue,
            line.ElementIds.Count,
            measured.Count,
            issue is null
                ? measured.ToDictionary(
                    element => element.Id,
                    element => Round((decimal)element.Value * choice.Factor * composition!.UnitCost!.Value),
                    StringComparer.Ordinal)
                : new Dictionary<string, decimal>(),
            isInRange
                ? measured.ToDictionary(
                    element => element.Id,
                    element => decimal.Round((decimal)element.Value * choice.Factor, 4, MidpointRounding.AwayFromZero),
                    StringComparer.Ordinal)
                : new Dictionary<string, decimal>(),
            inputs);
    }

    private static List<(string Id, double Value)> Measured(
        string measure, TakeoffLine line, Dictionary<string, TakeoffElement> elements)
    {
        if (measure == Count)
        {
            return [.. line.ElementIds.Select(id => (id, 1d))];
        }

        return [.. from id in line.ElementIds
                   from quantity in elements[id].Quantities
                   where quantity.Used && quantity.Name == measure
                   select (id, quantity.SiValue!.Value)];
    }

    private static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}

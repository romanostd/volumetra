using Volumetra.Costs;
using Volumetra.Takeoff;

namespace Volumetra.Budgets;

public static class BudgetCalculator
{
    public const string Count = "Count";

    private const double Largest = 1e12;

    public static Budget Calculate(
        IReadOnlyList<ModelTakeoffEntry> models, PriceTable prices, IEnumerable<BudgetChoice> choices) =>
        Calculate(models, prices, choices, []);

    public static Budget Calculate(
        IReadOnlyList<ModelTakeoffEntry> models,
        PriceTable prices,
        IEnumerable<BudgetChoice> choices,
        IEnumerable<Suggestion> suggestions)
    {
        var lines = models
            .SelectMany(model => model.Takeoff.Lines, (model, line) => (Key: (model.ModelId, line.Id), Line: line))
            .ToDictionary(line => line.Key, line => line.Line);
        var elements = models.ToDictionary(
            model => model.ModelId,
            model => model.Takeoff.Elements.ToDictionary(element => element.GlobalId, StringComparer.Ordinal),
            StringComparer.Ordinal);
        var items = choices
            .Select(ItemOf)
            .Concat(suggestions.Select(suggestion => ItemOf(suggestion.Choice) with { SuggestedFrom = suggestion.From }))
            .ToList();
        return new(
            prices.Reference,
            items,
            items.Sum(item => item.Total ?? 0),
            items.SelectMany(item => item.ElementCosts.Keys, (item, element) => (item.Model, element)).Distinct().Count(),
            lines.Sum(line => line.Value.ElementIds.Count(id => !elements[line.Key.ModelId][id].MeasuredInParts)));

        BudgetItem ItemOf(BudgetChoice choice) => lines.TryGetValue((choice.Model, choice.Line), out var line)
            ? Price(choice, line, elements[choice.Model], prices.Find(choice.Composition), prices.InputsOf(choice.Composition))
            : WithoutLine(choice, prices.Find(choice.Composition));
    }

    public static IEnumerable<string> MeasuresFor(TakeoffLine line, string unit) =>
        unit == "un" ? [Count] : line.Totals.Where(total => total.Unit == unit).Select(total => total.Name);

    private static BudgetItem WithoutLine(BudgetChoice choice, Composition? composition) => new(
        choice.Model,
        choice.Line,
        choice.Composition,
        composition?.Description,
        composition?.Unit,
        composition?.UnitCost,
        choice.Measure,
        choice.Factor,
        null,
        null,
        CostIssue.LineGone,
        0,
        0,
        new Dictionary<string, decimal>(),
        new Dictionary<string, decimal>(),
        null,
        null);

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

        decimal? total = issue is null ? Round(quantity!.Value * composition!.UnitCost!.Value) : null;

        return new(
            choice.Model,
            choice.Line,
            choice.Composition,
            composition?.Description,
            composition?.Unit,
            composition?.UnitCost,
            choice.Measure,
            choice.Factor,
            quantity,
            total,
            issue,
            line.ElementIds.Count,
            measured.Count,
            total is { } cost
                ? measured.ToDictionary(
                    element => element.Id,
                    element => Round(cost * Share(element.Value, sum!.Value)),
                    StringComparer.Ordinal)
                : new Dictionary<string, decimal>(),
            isInRange
                ? measured.ToDictionary(
                    element => element.Id,
                    element => decimal.Round((decimal)element.Value * choice.Factor, 4, MidpointRounding.AwayFromZero),
                    StringComparer.Ordinal)
                : new Dictionary<string, decimal>(),
            inputs,
            null);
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

    private static decimal Share(double value, double sum) => sum > 0 ? (decimal)value / (decimal)sum : 0;

    private static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}

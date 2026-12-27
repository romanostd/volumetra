using System.Text.Json.Serialization;
using Volumetra.Costs;

namespace Volumetra.Budgets;

public sealed record BudgetChoice(string Model, string Line, string Composition, string Measure, decimal Factor);

[JsonConverter(typeof(JsonStringEnumConverter<CostIssue>))]
public enum CostIssue
{
    LineGone,

    NoQuantity,

    NoPrice,

    NotInReference,

    OutOfRange,
}

public sealed record BudgetItem(
    string Model,
    string Line,
    string Code,
    string? Description,
    string? Unit,
    decimal? UnitCost,
    string Measure,
    decimal Factor,
    decimal? Quantity,
    decimal? Total,
    CostIssue? Issue,
    int Elements,
    int MeasuredElements,
    IReadOnlyDictionary<string, decimal> ElementCosts,
    IReadOnlyDictionary<string, decimal> ElementQuantities,
    IReadOnlyList<InputPerUnit>? Inputs);

public sealed record Budget(
    CostReference Reference, IReadOnlyList<BudgetItem> Items, decimal Total, int CostedElements, int Elements);

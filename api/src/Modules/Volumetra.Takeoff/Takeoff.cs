using System.ComponentModel;
using System.Text.Json.Serialization;
using Volumetra.Models;

namespace Volumetra.Takeoff;

[JsonConverter(typeof(JsonStringEnumConverter<QuantityIssue>))]
public enum QuantityIssue
{
    NoUnit,

    NotPositive,

    ContradictsDimensions,

    ContradictsVolume,

    Ambiguous,

    RepeatedInParts,

    CountedInParts,

    CountedInAnotherModel,
}

public sealed record CheckedQuantity(
    string Set,
    string Name,
    double Value,
    string? Unit,
    [property: Description("Entra nos totais. Sem isto e sem Issue, o valor só é mostrado, sem conferência.")] bool Used,
    QuantityIssue? Issue)
{
    [JsonIgnore]
    public double? SiValue { get; init; }
}

public sealed record TakeoffElement(
    string GlobalId,
    string Type,
    string? Name,
    string? TypeName,
    IReadOnlyList<Material> Materials,
    IReadOnlyList<CheckedQuantity> Quantities,
    [property: Description("É um conjunto, e as medidas estão nas partes dele.")] bool MeasuredInParts);

public sealed record Total(
    [property: Description("Nome da medida no IFC. Medidas de nomes diferentes nunca são somadas.")] string Name,
    [property: Description("Em m, m², m³ ou kg.")] double Value,
    string Unit,
    [property: Description("Quantos elementos da linha trazem esta medida.")] int Elements);

[Description("Elementos de mesma classe, tipo e material: o que se orça junto.")]
public sealed record TakeoffLine(
    [property: Description("Vem de classe, tipo e material: não muda quando os elementos da linha mudam.")] string Id,
    string Type,
    string? TypeName,
    IReadOnlyList<Material> Materials,
    IReadOnlyList<string> ElementIds,
    IReadOnlyList<Total> Totals);

public sealed record ModelTakeoff(IReadOnlyList<TakeoffElement> Elements, IReadOnlyList<TakeoffLine> Lines);

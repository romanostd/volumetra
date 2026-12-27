using System.Text.Json.Serialization;

namespace Volumetra.Costs;

[JsonConverter(typeof(JsonStringEnumConverter<InputKind>))]
public enum InputKind
{
    Material,

    Labor,

    Equipment,

    Other,

    Unclassified,
}

public sealed record Input(string Code, string Description, string Unit, InputKind Kind);

public sealed record CompositionPart(string Code, decimal Coefficient, bool IsComposition);

public sealed record Breakdown(
    IReadOnlyList<Input> Inputs, IReadOnlyDictionary<string, IReadOnlyList<CompositionPart>> Parts);

public sealed record InputPerUnit(Input Input, decimal Quantity);

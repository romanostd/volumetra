using System.Text.Json.Serialization;
using Volumetra.Models;

namespace Volumetra.Takeoff;

/// <summary>Por que um valor gravado no arquivo não entra no quantitativo.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<QuantityIssue>))]
public enum QuantityIssue
{
    /// <summary>O arquivo não declara a unidade, ou ela não tem conversão.</summary>
    NoUnit,

    NotPositive,

    /// <summary>Não cabe no comprimento, altura, largura ou seção gravados no mesmo elemento.</summary>
    ContradictsDimensions,

    /// <summary>Área × espessura não dá o volume gravado no mesmo elemento.</summary>
    ContradictsVolume,

    /// <summary>A mesma medida aparece com valores diferentes, e nada no arquivo diz qual vale.</summary>
    Ambiguous,

    /// <summary>Peças de classes diferentes do mesmo conjunto trazem o mesmo volume: ele é do conjunto, e não de cada uma.</summary>
    RepeatedInParts,

    /// <summary>As partes deste conjunto já trazem a medida; somar os dois contaria em dobro.</summary>
    CountedInParts,
}

/// <param name="Used">Entra nos totais. Sem isto e sem Issue, o valor só é mostrado, sem conferência.</param>
public sealed record CheckedQuantity(string Set, string Name, double Value, string? Unit, bool Used, QuantityIssue? Issue)
{
    /// <summary>Em m, m², m³ ou kg, como os totais. O site mostra o valor gravado e não precisa deste.</summary>
    [JsonIgnore]
    public double? SiValue { get; init; }
}

/// <param name="MeasuredInParts">É um conjunto, e as medidas estão nas partes dele.</param>
public sealed record TakeoffElement(
    string GlobalId,
    string Type,
    string? Name,
    string? TypeName,
    IReadOnlyList<Material> Materials,
    IReadOnlyList<CheckedQuantity> Quantities,
    bool MeasuredInParts);

/// <param name="Name">Nome da medida no IFC. Medidas de nomes diferentes nunca são somadas.</param>
/// <param name="Value">Em m, m², m³ ou kg.</param>
/// <param name="Elements">Quantos elementos da linha trazem esta medida.</param>
public sealed record Total(string Name, double Value, string Unit, int Elements);

/// <summary>Elementos de mesma classe, tipo e material: o que se orça junto.</summary>
public sealed record TakeoffLine(
    string Type,
    string? TypeName,
    IReadOnlyList<Material> Materials,
    IReadOnlyList<string> ElementIds,
    IReadOnlyList<Total> Totals);

public sealed record ModelTakeoff(IReadOnlyList<TakeoffElement> Elements, IReadOnlyList<TakeoffLine> Lines);

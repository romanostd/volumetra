using System.Text.Json.Serialization;

namespace Volumetra.Models;

[JsonConverter(typeof(JsonStringEnumConverter<Measure>))]
public enum Measure
{
    Length,
    Area,
    Volume,
    Weight,
    Count,
}

/// <param name="Unit">Null quando o arquivo não declara a unidade.</param>
/// <param name="SiValue">O mesmo valor em m, m², m³ ou kg. Null quando não dá para converter.</param>
public sealed record Quantity(string Set, string Name, Measure Measure, double Value, string? Unit, double? SiValue);

/// <param name="Thickness">Espessura da camada, em metros. Null quando o material não é uma camada.</param>
public sealed record Material(string Name, double? Thickness);

/// <param name="TypeName">Nome do tipo no modelo, como "Parede 15 cm". Null quando o elemento não tem tipo.</param>
/// <param name="PartOf">GlobalId do conjunto a que pertence, como o telhado de uma água.</param>
/// <param name="Materials">Na ordem das camadas.</param>
/// <param name="Quantities">Como estão no arquivo, sem conferência. Vazio quando não há nenhuma.</param>
public sealed record BuildingElement(
    string GlobalId,
    string Type,
    string? Name,
    string? TypeName,
    string? PartOf,
    IReadOnlyList<Material> Materials,
    IReadOnlyList<Quantity> Quantities);

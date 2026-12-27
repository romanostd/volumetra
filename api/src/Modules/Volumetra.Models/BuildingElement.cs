using System.ComponentModel;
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

public sealed record Quantity(string Set, string Name, Measure Measure, double Value, string? Unit, double? SiValue);

public sealed record Material(
    string Name,
    [property: Description("Espessura da camada, em metros. Null quando o material não é uma camada.")] double? Thickness);

public sealed record BuildingElement(
    string GlobalId,
    string Type,
    string? Name,
    string? TypeName,
    string? PartOf,
    IReadOnlyList<Material> Materials,
    IReadOnlyList<Quantity> Quantities);

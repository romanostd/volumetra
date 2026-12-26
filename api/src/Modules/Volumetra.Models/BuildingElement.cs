namespace Volumetra.Models;

/// <param name="Unit">Null quando o arquivo não declara a unidade.</param>
public sealed record Quantity(string Set, string Name, double Value, string? Unit);

/// <param name="Quantities">Vazio quando o IFC não traz quantidade gravada para o elemento.</param>
public sealed record BuildingElement(
    string GlobalId,
    string Type,
    string? Name,
    IReadOnlyList<Quantity> Quantities);

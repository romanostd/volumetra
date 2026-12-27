namespace Volumetra.Models;

public sealed record ModelElements(string ModelId, string Name, IReadOnlyList<BuildingElement> Elements);

public sealed record ProjectModels(string Name, bool CountRepetitions, IReadOnlyList<ModelElements> Models);

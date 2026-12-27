namespace Volumetra.Costs;

public sealed record CostReference(
    string Id, string Source, string State, string Month, string Basis, string Credit, string Url, bool IsFictional);

public sealed record PublishedMonth(string Month, int Compositions, int Tables);

public sealed record Composition(string Code, string Description, string Unit, decimal? UnitCost);

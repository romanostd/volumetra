namespace Volumetra.Takeoff;

public sealed record ModelTakeoffEntry(string ModelId, string Name, ModelTakeoff Takeoff);

public sealed record Repetition(
    string GlobalId,
    string Type,
    string? Name,
    string CountedIn,
    IReadOnlyList<string> RepeatedIn,
    bool HasDifferentQuantities);

public sealed record ProjectTakeoff(
    IReadOnlyList<ModelTakeoffEntry> Models,
    IReadOnlyList<Repetition> Repetitions,
    bool CountRepetitions);

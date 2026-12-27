using Volumetra.Models;

namespace Volumetra.Takeoff;

public static class ProjectTakeoffCalculator
{
    private static readonly IReadOnlySet<string> Nothing = new HashSet<string>();

    public static ProjectTakeoff Calculate(IReadOnlyList<ModelElements> models, bool countRepetitions)
    {
        var alone = models
            .Select(model => new ModelTakeoffEntry(model.ModelId, model.Name, TakeoffCalculator.Calculate(model.Elements)))
            .ToList();
        var repetitions = FindRepetitions(alone);
        if (countRepetitions || repetitions.Count == 0)
        {
            return new(alone, repetitions, countRepetitions);
        }

        var countedElsewhere = repetitions
            .SelectMany(repetition => repetition.RepeatedIn, (repetition, modelId) => (modelId, repetition.GlobalId))
            .GroupBy(repeated => repeated.modelId, repeated => repeated.GlobalId)
            .ToDictionary(group => group.Key, group => (IReadOnlySet<string>)group.ToHashSet(StringComparer.Ordinal));
        return new(
            [.. models.Select(model => new ModelTakeoffEntry(
                model.ModelId,
                model.Name,
                TakeoffCalculator.Calculate(model.Elements, countedElsewhere.GetValueOrDefault(model.ModelId, Nothing))))],
            repetitions,
            countRepetitions);
    }

    private static List<Repetition> FindRepetitions(IReadOnlyList<ModelTakeoffEntry> models) =>
    [
        .. models
            .SelectMany(model => model.Takeoff.Elements, (model, element) => new Occurrence(model.ModelId, element))
            .GroupBy(occurrence => occurrence.Element.GlobalId, StringComparer.Ordinal)
            .Where(same => same.Count() > 1)
            .Select(same => ToRepetition([.. same])),
    ];

    private static Repetition ToRepetition(IReadOnlyList<Occurrence> occurrences)
    {
        var counted = occurrences.FirstOrDefault(occurrence => occurrence.IsMeasured) ?? occurrences[0];
        return new(
            counted.Element.GlobalId,
            counted.Element.Type,
            counted.Element.Name,
            counted.ModelId,
            [.. occurrences.Where(occurrence => occurrence != counted).Select(occurrence => occurrence.ModelId)],
            occurrences.Any(occurrence => !occurrence.HasSameQuantitiesAs(counted)));
    }

    private sealed record Occurrence(string ModelId, TakeoffElement Element)
    {
        private readonly IReadOnlyList<(string Name, double Value, string? Unit)> _used =
        [
            .. Element.Quantities
                .Where(quantity => quantity.Used)
                .Select(quantity => (quantity.Name, quantity.Value, quantity.Unit))
                .Order(),
        ];

        public bool IsMeasured => Element.MeasuredInParts || _used.Count > 0;

        public bool HasSameQuantitiesAs(Occurrence other) =>
            Element.MeasuredInParts == other.Element.MeasuredInParts && _used.SequenceEqual(other._used);
    }
}

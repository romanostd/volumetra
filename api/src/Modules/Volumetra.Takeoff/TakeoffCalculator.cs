using System.Security.Cryptography;
using System.Text.Json;
using Volumetra.Models;

namespace Volumetra.Takeoff;

public static class TakeoffCalculator
{
    private static readonly IReadOnlySet<string> Nothing = new HashSet<string>();

    public static ModelTakeoff Calculate(IReadOnlyList<BuildingElement> elements) => Calculate(elements, Nothing);

    internal static ModelTakeoff Calculate(
        IReadOnlyList<BuildingElement> elements, IReadOnlySet<string> countedInAnotherModel)
    {
        var checks = elements.Select(element => new ElementCheck(element)).ToList();
        WithdrawRepeatedVolumes(elements, checks);
        var inParts = MeasuredInParts(elements, checks);

        var checkedElements = new List<TakeoffElement>(elements.Count);
        var lines = new Dictionary<LineKey, Line>();
        for (var i = 0; i < elements.Count; i++)
        {
            var (element, check) = (elements[i], checks[i]);
            var partMeasures = inParts.GetValueOrDefault(element.GlobalId, []);
            foreach (var q in check.Used.Where(q => partMeasures.Contains(element.Quantities[q].Measure)).ToList())
            {
                check.Withdraw(q, QuantityIssue.CountedInParts);
            }

            var isRepeated = countedInAnotherModel.Contains(element.GlobalId);
            if (isRepeated)
            {
                check.Used.ToList().ForEach(q => check.Withdraw(q, QuantityIssue.CountedInAnotherModel));
            }

            checkedElements.Add(new(
                element.GlobalId,
                element.Type,
                element.Name,
                element.TypeName,
                element.Materials,
                [.. element.Quantities.Select((quantity, q) => new CheckedQuantity(
                    quantity.Set,
                    quantity.Name,
                    quantity.Value,
                    quantity.Unit,
                    check.Used.Contains(q),
                    check.IssueOf(q))
                {
                    SiValue = quantity.SiValue,
                })],
                partMeasures.Count > 0));

            if (isRepeated)
            {
                continue;
            }

            var type = ElementCheck.Canonical(element.Type);
            var key = new LineKey(type, element.TypeName, string.Join(
                '\n', element.Materials.Select(material => FormattableString.Invariant($"{material.Name}\t{material.Thickness}"))));
            if (!lines.TryGetValue(key, out var line))
            {
                lines[key] = line = new(key.ToId(), type, element.TypeName, element.Materials);
            }

            line.Add(element.GlobalId, check.Used.Select(q => element.Quantities[q]));
        }

        return new(
            checkedElements,
            [.. lines
                .OrderBy(line => line.Key.Type, StringComparer.Ordinal)
                .ThenBy(line => line.Key.TypeName, StringComparer.Ordinal)
                .ThenBy(line => line.Key.Materials, StringComparer.Ordinal)
                .Select(line => line.Value.ToTakeoffLine())]);
    }

    private static void WithdrawRepeatedVolumes(IReadOnlyList<BuildingElement> elements, List<ElementCheck> checks)
    {
        var repeated =
            from i in Enumerable.Range(0, elements.Count)
            where elements[i].PartOf is not null
            from q in checks[i].Used
            let quantity = elements[i].Quantities[q]
            where quantity.Measure == Measure.Volume
            group (Element: i, Quantity: q) by (elements[i].PartOf, quantity.SiValue) into same
            where same.Select(part => ElementCheck.Canonical(elements[part.Element].Type)).Distinct().Count() > 1
            from part in same
            select part;
        foreach (var (element, quantity) in repeated.ToList())
        {
            checks[element].Withdraw(quantity, QuantityIssue.RepeatedInParts);
        }
    }

    private static Dictionary<string, HashSet<Measure>> MeasuredInParts(
        IReadOnlyList<BuildingElement> elements, List<ElementCheck> checks)
    {
        var parents = elements.ToDictionary(element => element.GlobalId, element => element.PartOf, StringComparer.Ordinal);
        var measured = new Dictionary<string, HashSet<Measure>>(StringComparer.Ordinal);
        for (var i = 0; i < elements.Count; i++)
        {
            var measures = checks[i].Used.Select(q => elements[i].Quantities[q].Measure).ToList();
            var visited = new HashSet<string>(StringComparer.Ordinal) { elements[i].GlobalId };
            for (var parent = elements[i].PartOf;
                measures.Count > 0 && parent is not null && visited.Add(parent);
                parent = parents.GetValueOrDefault(parent))
            {
                if (!measured.TryGetValue(parent, out var ofParent))
                {
                    measured[parent] = ofParent = [];
                }

                ofParent.UnionWith(measures);
            }
        }

        return measured;
    }

    private sealed record LineKey(string Type, string? TypeName, string Materials)
    {
        public string ToId() => Convert.ToHexStringLower(
            SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(this)).AsSpan(0, 8));
    }

    private sealed class Line(string id, string type, string? typeName, IReadOnlyList<Material> materials)
    {
        private readonly List<string> _elements = [];
        private readonly Dictionary<(string Name, Measure Measure), (double Value, int Elements)> _totals = [];

        public void Add(string globalId, IEnumerable<Quantity> used)
        {
            _elements.Add(globalId);
            foreach (var quantity in used)
            {
                var (value, count) = _totals.GetValueOrDefault((quantity.Name, quantity.Measure));
                _totals[(quantity.Name, quantity.Measure)] = (value + quantity.SiValue!.Value, count + 1);
            }
        }

        public TakeoffLine ToTakeoffLine() => new(
            id,
            type,
            typeName,
            materials,
            _elements,
            [.. _totals
                .OrderBy(total => total.Key.Measure)
                .ThenBy(total => total.Key.Name, StringComparer.Ordinal)
                .Select(total => new Total(total.Key.Name, total.Value.Value, Unit(total.Key.Measure), total.Value.Elements))]);

        private static string Unit(Measure measure) => measure switch
        {
            Measure.Length => "m",
            Measure.Area => "m²",
            Measure.Volume => "m³",
            Measure.Weight => "kg",
            _ => throw new ArgumentOutOfRangeException(nameof(measure), measure, null),
        };
    }
}

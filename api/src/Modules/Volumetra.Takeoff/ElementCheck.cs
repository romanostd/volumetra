using Volumetra.Models;

namespace Volumetra.Takeoff;

internal sealed class ElementCheck
{
    private const double Tolerance = 1.10;
    private const double ConversionNoise = 1e-6;

    private static readonly string[] Areas = ["NetSideArea", "NetArea", "Area", "GrossSideArea", "GrossArea"];
    private static readonly string[] Volumes = ["NetVolume", "GrossVolume"];
    private static readonly string[] Weights = ["NetWeight", "GrossWeight"];
    private static readonly string[] Lengths = ["Length"];

    private readonly IReadOnlyList<Quantity> _recorded;
    private readonly List<int> _candidates;
    private readonly QuantityIssue?[] _issues;

    public ElementCheck(BuildingElement element)
    {
        _recorded = element.Quantities;
        _issues = new QuantityIssue?[_recorded.Count];
        var all = Enumerable.Range(0, _recorded.Count).ToList();
        var standard = all.Where(i => IsStandard(_recorded[i].Set)).ToList();
        _candidates = standard.Count > 0 ? standard : all;

        var type = Canonical(element.Type);
        switch (type)
        {
            case "IfcWall":
                CheckWall();
                break;
            case "IfcSlab" or "IfcPlate":
                CheckFlat();
                break;
            case "IfcBeam" or "IfcColumn" or "IfcMember" or "IfcPile":
                CheckLinear();
                break;
            case "IfcDoor" or "IfcWindow":
                CheckOpening();
                break;
        }

        var hasAddableLength = type is not ("IfcSlab" or "IfcPlate");
        Used = [.. new[]
        {
            Choose(Measure.Length, hasAddableLength ? Lengths : []),
            Choose(Measure.Area, Areas),
            Choose(Measure.Volume, Volumes),
            Choose(Measure.Weight, Weights),
        }.OfType<int>()];
    }

    public List<int> Used { get; }

    public QuantityIssue? IssueOf(int index) => _issues[index];

    public void Withdraw(int index, QuantityIssue issue)
    {
        Used.Remove(index);
        _issues[index] = issue;
    }

    public static string Canonical(string type) => type.Replace("StandardCase", "").Replace("ElementedCase", "");

    private static bool IsStandard(string set) =>
        set.StartsWith("Qto_", StringComparison.Ordinal) || set == "BaseQuantities";

    private static bool Agree(double a, double b) => a <= b * Tolerance && b <= a * Tolerance;

    private void CheckWall()
    {
        var face = Dimension("Length") * Dimension("Height");
        var solid = face * Dimension("Width");
        Refuse(["NetSideArea", "GrossSideArea"], area => area > face * Tolerance, QuantityIssue.ContradictsDimensions);
        Refuse(Volumes, volume => volume > solid * Tolerance, QuantityIssue.ContradictsDimensions);
    }

    private void CheckLinear()
    {
        var solid = Dimension("Length") * Largest(["CrossSectionArea"]);
        Refuse(Volumes, volume => volume > solid * Tolerance, QuantityIssue.ContradictsDimensions);
    }

    private void CheckOpening()
    {
        var opening = Dimension("Height") * Dimension("Width");
        Refuse(["Area"], area => opening is { } expected && !Agree(area, expected), QuantityIssue.ContradictsDimensions);
    }

    private void CheckFlat()
    {
        if (Dimension("Width") is not { } thickness)
        {
            return;
        }

        string[] areas = ["NetArea", "GrossArea"];
        var largest = Largest(areas);
        var smallestRecorded = Smallest(Volumes);
        Refuse(Volumes, volume => volume > largest * thickness * Tolerance, QuantityIssue.ContradictsDimensions);
        var reference = Smallest(["NetVolume"])
            ?? Smallest(Volumes)
            ?? smallestRecorded;
        Refuse(["NetArea"], area => reference is { } volume && !Agree(area * thickness, volume), QuantityIssue.ContradictsVolume);
        Refuse(["GrossArea"], area => area * thickness * Tolerance < reference, QuantityIssue.ContradictsVolume);
    }

    private double? Dimension(string name)
    {
        var values = Values([name]).Distinct().ToList();
        return values.Count == 1 ? values[0] : null;
    }

    private IEnumerable<double> Values(string[] names) => _candidates
        .Where(i => names.Contains(_recorded[i].Name) && _issues[i] is null)
        .Select(i => _recorded[i].SiValue)
        .OfType<double>()
        .Where(value => value > 0 && double.IsFinite(value));

    private double? Largest(string[] names) => Values(names).Select(value => (double?)value).Max();

    private double? Smallest(string[] names) => Values(names).Select(value => (double?)value).Min();

    private void Refuse(string[] names, Func<double, bool> isWrong, QuantityIssue issue)
    {
        foreach (var i in _candidates.Where(i => names.Contains(_recorded[i].Name)))
        {
            if (_recorded[i].SiValue is { } value && value > 0 && isWrong(value))
            {
                _issues[i] ??= issue;
            }
        }
    }

    private int? Choose(Measure measure, string[] names)
    {
        int? chosen = null;
        foreach (var name in names)
        {
            var same = _candidates.Where(i => _recorded[i].Name == name && _recorded[i].Measure == measure).ToList();
            foreach (var i in same)
            {
                _issues[i] ??= _recorded[i].SiValue switch
                {
                    null => QuantityIssue.NoUnit,
                    <= 0 => QuantityIssue.NotPositive,
                    _ => null,
                };
            }

            var valid = same.Where(i => _issues[i] is null).ToList();
            if (valid.Count > 1 && !valid.All(i => IsSame(_recorded[i].SiValue!.Value, _recorded[valid[0]].SiValue!.Value)))
            {
                valid.ForEach(i => _issues[i] = QuantityIssue.Ambiguous);
                valid.Clear();
            }

            chosen ??= valid.Count > 0 ? valid[0] : null;
        }

        return chosen;
    }

    private static bool IsSame(double a, double b) => Math.Abs(a - b) <= ConversionNoise * Math.Max(a, b);
}

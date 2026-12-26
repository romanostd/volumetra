using Volumetra.Models;

namespace Volumetra.Takeoff;

/// <summary>
/// Escolhe, entre os valores gravados num elemento, o que vale para cada medida (ADR 0009). As outras
/// medidas gravadas servem para recusar um valor impossível, nunca para calcular um que falta.
/// </summary>
internal sealed class ElementCheck
{
    // As dimensões são nominais, e os encontros entre paredes mudam um pouco o volume. Os erros de
    // unidade que se quer pegar são de mil vezes para cima.
    private const double Tolerance = 1.10;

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
        // Um conjunto próprio do programa pode usar os mesmos nomes com outro sentido.
        var all = Enumerable.Range(0, _recorded.Count).ToList();
        var standard = all.Where(i => IsStandard(_recorded[i].Set)).ToList();
        _candidates = standard.Count > 0 ? standard : all;

        var isFlat = false;
        switch (Canonical(element.Type))
        {
            case "IfcWall":
                var face = Dimension("Length") * Dimension("Height");
                Refuse(["NetSideArea", "GrossSideArea"], area => area > face * Tolerance, QuantityIssue.ContradictsDimensions);
                Refuse(Volumes, volume => volume > face * Dimension("Width") * Tolerance, QuantityIssue.ContradictsDimensions);
                break;
            case "IfcSlab" or "IfcPlate":
                isFlat = true;
                CheckFlat();
                break;
            case "IfcBeam" or "IfcColumn" or "IfcMember" or "IfcPile":
                var solid = Dimension("Length") * Values(["CrossSectionArea"]).Select(value => (double?)value).Max();
                Refuse(Volumes, volume => volume > solid * Tolerance, QuantityIssue.ContradictsDimensions);
                break;
            case "IfcDoor" or "IfcWindow":
                // O padrão só admite altura e largura quando a esquadria é retangular.
                var opening = Dimension("Height") * Dimension("Width");
                Refuse(["Area"], area => opening is { } expected && !Agree(area, expected), QuantityIssue.ContradictsDimensions);
                break;
        }

        // O comprimento de uma laje é só um dos lados dela; não é algo que se some.
        Used = [.. new[]
        {
            Choose(Measure.Length, isFlat ? [] : Lengths),
            Choose(Measure.Area, Areas),
            Choose(Measure.Volume, Volumes),
            Choose(Measure.Weight, Weights),
        }.OfType<int>()];
    }

    /// <summary>Posições dos valores escolhidos, no máximo um por medida.</summary>
    public List<int> Used { get; }

    public QuantityIssue? IssueOf(int index) => _issues[index];

    /// <summary>Recusa um valor já escolhido, por algo que só se vê comparando elementos.</summary>
    public void Withdraw(int index, QuantityIssue issue)
    {
        Used.Remove(index);
        _issues[index] = issue;
    }

    /// <summary>"IfcWallStandardCase" só diz como a geometria foi feita; continua sendo parede.</summary>
    public static string Canonical(string type) => type.Replace("StandardCase", "").Replace("ElementedCase", "");

    private static bool IsStandard(string set) =>
        set.StartsWith("Qto_", StringComparison.Ordinal) || set == "BaseQuantities";

    private static bool Agree(double a, double b) => a <= b * Tolerance && b <= a * Tolerance;

    // Na laje e na chapa, "Width" é a espessura, e o padrão só admite área em peça de espessura
    // constante. Logo, área líquida × espessura = volume líquido.
    private void CheckFlat()
    {
        if (Dimension("Width") is not { } thickness)
        {
            return;
        }

        string[] areas = ["NetArea", "GrossArea"];
        var largest = Values(areas).Select(value => (double?)value).Max();
        // Guardado antes: se nenhum volume passar, a área também não tem com o que concordar.
        var smallest = Values(Volumes).Select(value => (double?)value).Min();
        Refuse(Volumes, volume => volume > largest * thickness * Tolerance, QuantityIssue.ContradictsDimensions);
        var reference = Values(["NetVolume"]).Select(value => (double?)value).Min()
            ?? Values(Volumes).Select(value => (double?)value).Min()
            ?? smallest;
        Refuse(["NetArea"], area => reference is { } volume && !Agree(area * thickness, volume), QuantityIssue.ContradictsVolume);
        Refuse(["GrossArea"], area => area * thickness * Tolerance < reference, QuantityIssue.ContradictsVolume);
    }

    /// <summary>Só vale como referência a dimensão gravada com um valor só.</summary>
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

    // Repetido em outra unidade, o mesmo valor muda nas últimas casas.
    private static bool IsSame(double a, double b) => Math.Abs(a - b) <= 1e-6 * Math.Max(a, b);
}

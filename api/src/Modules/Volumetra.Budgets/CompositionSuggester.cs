using System.Globalization;
using System.Text;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;

namespace Volumetra.Budgets;

public sealed record Suggestion(BudgetChoice Choice, string From)
{
    public (string Model, string Line, string Composition) Key => (Choice.Model, Choice.Line, Choice.Composition);
}

public static class CompositionSuggester
{
    private const string Source = "SINAPI";

    public static IReadOnlyList<Suggestion> Suggest(IReadOnlyList<ModelTakeoffEntry> models, PriceTable prices) =>
        [.. from model in models
            let widths = WidthsOf(model.Takeoff)
            from line in model.Takeoff.Lines
            from suggestion in Suggest(model.ModelId, line, widths, prices)
            select suggestion];

    private static IReadOnlyList<Suggestion> Suggest(
        string model, TakeoffLine line, IReadOnlyDictionary<string, double> widths, PriceTable prices)
    {
        if (prices.Reference.Source != Source || prices.Reference.IsFictional)
        {
            return [];
        }

        return [.. ForLine(line, widths)
            .Where(found => prices.Find(found.Code) is { UnitCost: not null } composition && composition.Unit == found.Unit)
            .GroupBy(found => found.Code)
            .Select(same => (Found: same.First(), Factor: same.Sum(found => found.Factor)))
            .Select(match => (match.Found, match.Factor, Measure: MeasureFor(line, match.Found.Unit)))
            .Where(match => match.Measure is not null)
            .Select(match => new Suggestion(
                new(model, line.Id, match.Found.Code, match.Measure!, match.Factor), match.Found.From))];
    }

    private static IEnumerable<Found> ForLine(TakeoffLine line, IReadOnlyDictionary<string, double> widths)
    {
        var layers = line.Materials.Where(material => material.Thickness > 0).ToList();
        var found = line.Type switch
        {
            "IfcWall" => WallLayers(layers),
            "IfcSlab" or "IfcCovering" => Sized(SuggestionRules.FloorLayers, layers),
            "IfcDoor" => WoodenDoor(line, widths),
            _ => [],
        };
        return found.Concat(Whole(line, layers));
    }

    private static List<Found> WallLayers(List<Material> layers)
    {
        var masonry = Sized(SuggestionRules.WallLayers, layers);
        if (masonry.Count == 0)
        {
            return masonry;
        }

        var plaster = layers.Where(layer => Matches(layer.Name, SuggestionRules.PlasterWords, SuggestionRules.PlasterExceptions));
        return [.. masonry, .. plaster.SelectMany(layer =>
            PlasterCodes(layer).Select(code => new Found(code, "m²", 1, layer.Name)))];
    }

    private static IReadOnlyList<string> PlasterCodes(Material layer) =>
        Matches(layer.Name, SuggestionRules.OuterWords, [])
            ? SuggestionRules.OuterPlasterCodes
            : SuggestionRules.InnerPlasterCodes;

    private static List<Found> Sized(IReadOnlyList<LayerRule> rules, List<Material> layers) =>
        [.. from layer in layers
            let rule = rules.FirstOrDefault(rule => Matches(layer.Name, rule.Words, rule.Except))
            where rule is not null
            let code = Closest(rule, layer.Thickness!.Value)
            where code is not null
            select new Found(code, "m²", 1, layer.Name)];

    private static IEnumerable<Found> WoodenDoor(TakeoffLine line, IReadOnlyDictionary<string, double> widths)
    {
        var rule = SuggestionRules.WoodenDoor;
        var description = Texts(line).FirstOrDefault(text => Matches(text, rule.Words, []));
        if (description is null || Texts(line).Any(text => Matches(text, rule.Except, [])))
        {
            return [];
        }

        var codes = line.ElementIds
            .Select(id => widths.TryGetValue(id, out var width) ? Closest(rule, width) : null)
            .Distinct()
            .ToList();
        return codes is [{ } code] ? [new(code, "un", 1, description)] : [];
    }

    private static Dictionary<string, double> WidthsOf(ModelTakeoff takeoff) => (
        from element in takeoff.Elements
        let width = element.Quantities.FirstOrDefault(quantity => quantity is { Name: "Width", SiValue: > 0 })
        where width is not null
        select (element.GlobalId, Width: width.SiValue!.Value))
        .ToDictionary(element => element.GlobalId, element => element.Width, StringComparer.Ordinal);

    private static IEnumerable<Found> Whole(TakeoffLine line, List<Material> layers) =>
        from rule in SuggestionRules.Whole
        where rule.Types.Contains(line.Type)
        let text = Texts(line).FirstOrDefault(text => Matches(text, rule.Words, rule.Except))
        where text is not null
        let factor = rule.Unit == "m³" ? VolumeShare(rule, line, layers) : 1
        where factor > 0
        from code in rule.Codes
        select new Found(code, rule.Unit, factor, text);

    private static decimal VolumeShare(WholeRule rule, TakeoffLine line, List<Material> layers)
    {
        if (layers.Count == 0)
        {
            return line.Materials.Count > 1 ? 0 : 1;
        }

        var all = layers.Sum(layer => layer.Thickness!.Value);
        var matching = layers.Where(layer => Matches(layer.Name, rule.Words, rule.Except)).Sum(layer => layer.Thickness!.Value);
        return decimal.Round((decimal)(matching / all), 4);
    }

    private static string? MeasureFor(TakeoffLine line, string unit)
    {
        var names = unit switch
        {
            "un" => [BudgetCalculator.Count],
            "m²" => SuggestionRules.AreaNames,
            "m³" => SuggestionRules.VolumeNames,
            _ => SuggestionRules.LengthNames,
        };
        var available = BudgetCalculator.MeasuresFor(line, unit).ToHashSet(StringComparer.Ordinal);
        return names.FirstOrDefault(available.Contains);
    }

    private static string? Closest(LayerRule rule, double size)
    {
        var closest = rule.Sizes.MinBy(option => Math.Abs(option.Size - size))!;
        return Math.Abs(closest.Size - size) <= rule.Tolerance + 1e-9 ? closest.Code : null;
    }

    private static IEnumerable<string> Texts(TakeoffLine line)
    {
        var names = line.Materials.Select(material => material.Name);
        return line.TypeName is { } type ? names.Append(type) : names;
    }

    private static bool Matches(string text, IReadOnlyList<string> words, IReadOnlyList<string> except)
    {
        var simple = Simplify(text);
        return words.Any(word => Contains(simple, word)) && !except.Any(word => Contains(simple, word));
    }

    private static bool Contains(string text, string word) => text.Contains($" {word}", StringComparison.Ordinal);

    private static string Simplify(string text)
    {
        var simple = new StringBuilder(" ", text.Length + 1);
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                simple.Append(char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ');
            }
        }

        return simple.ToString();
    }

    private sealed record Found(string Code, string Unit, decimal Factor, string From);
}

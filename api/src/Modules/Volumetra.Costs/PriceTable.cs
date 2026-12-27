using System.Globalization;
using System.Text;

namespace Volumetra.Costs;

public sealed record ReferenceFile(
    CostReference Reference, IReadOnlyList<Composition> Compositions, Breakdown? Breakdown = null);

public sealed class PriceTable(ReferenceFile file)
{
    private readonly Dictionary<string, Composition> _byCode =
        file.Compositions.ToDictionary(composition => composition.Code, StringComparer.Ordinal);

    private readonly List<(Composition Composition, string Text)> _entries =
        [.. file.Compositions.Select(composition => (composition, Simplify($"{composition.Description} {composition.Code}")))];

    private readonly InputExplosion? _explosion = file.Breakdown is { } breakdown ? new(breakdown) : null;

    public CostReference Reference => file.Reference;

    public Composition? Find(string code) => _byCode.GetValueOrDefault(code);

    public IReadOnlyList<InputPerUnit>? InputsOf(string code) => _explosion?.For(code);

    public IReadOnlyList<Composition> Search(string text, IReadOnlyCollection<string> units, int limit)
    {
        var words = Simplify(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return [.. _entries
            .Where(entry => units.Count == 0 || units.Contains(entry.Composition.Unit))
            .Where(entry => words.All(word => entry.Text.Contains(word, StringComparison.Ordinal)))
            .OrderBy(entry => words.Sum(word => entry.Text.IndexOf(word, StringComparison.Ordinal)))
            .ThenBy(entry => entry.Text.Length)
            .ThenBy(entry => entry.Composition.Code, StringComparer.Ordinal)
            .Take(limit)
            .Select(entry => entry.Composition)];
    }

    private static string Simplify(string text)
    {
        var simple = new StringBuilder(text.Length);
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                simple.Append(char.ToLowerInvariant(character));
            }
        }

        return simple.ToString();
    }
}

namespace Volumetra.Costs;

internal sealed class InputExplosion(Breakdown breakdown)
{
    private const int DeepestNesting = 20;

    private readonly Dictionary<string, Input> _inputs =
        breakdown.Inputs.ToDictionary(input => input.Code, StringComparer.Ordinal);

    public IReadOnlyList<InputPerUnit>? For(string composition)
    {
        var quantities = new Dictionary<string, decimal>(StringComparer.Ordinal);
        return Add(composition, 1, 0, quantities)
            ? [.. quantities
                .Select(quantity => new InputPerUnit(_inputs[quantity.Key], quantity.Value))
                .OrderBy(input => input.Input.Kind)
                .ThenBy(input => input.Input.Description, StringComparer.Ordinal)]
            : null;
    }

    private bool Add(string composition, decimal factor, int depth, Dictionary<string, decimal> quantities) =>
        depth < DeepestNesting
        && breakdown.Parts.TryGetValue(composition, out var parts)
        && parts.All(part => part.IsComposition
            ? Add(part.Code, factor * part.Coefficient, depth + 1, quantities)
            : AddInput(part, factor, quantities));

    private bool AddInput(CompositionPart part, decimal factor, Dictionary<string, decimal> quantities)
    {
        quantities[part.Code] = quantities.GetValueOrDefault(part.Code) + (factor * part.Coefficient);
        return _inputs.ContainsKey(part.Code);
    }
}

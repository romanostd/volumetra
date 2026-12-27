using Volumetra.Costs;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class PriceTableTests
{
    private static readonly PriceTable Prices = new(new(
        Reference("sp-2026-11", "2026-11"),
        [
            new("30", "REGULARIZAÇÃO DE PISO SOBRE ALVENARIA", "m²", 1),
            new("20", "ALVENARIA DE BLOCO CERÂMICO", "m²", 1),
            new("10", "ALVENARIA DE PEDRA", "m³", 1),
        ]));

    private static CostReference Reference(string id, string month) => new(id, "Teste", "SP", month, "", "", "", true);

    private static IEnumerable<string> Search(string text, params string[] units) =>
        Prices.Search(text, units, 20).Select(composition => composition.Code);

    [Fact]
    public void Search_ignores_accents_and_word_order_and_prefers_what_starts_with_the_word()
    {
        Assert.Equal(["20"], Search("ceramico Alvenaria"));
        Assert.Equal(["10", "20", "30"], Search("alvenaria"));
        Assert.Equal(["20", "30"], Search("alvenaria", "m²"));
        Assert.Equal(["30"], Search("30"));
        Assert.Empty(Search("telhado"));
    }

    [Fact]
    public void Newest_published_reference_comes_first()
    {
        var published = new PublishedReferences([new(Reference("a", "2026-10"), []), new(Reference("b", "2026-11"), [])]);

        Assert.Equal(["b", "a"], published.Tables.Select(table => table.Reference.Id));
    }

    [Fact]
    public void Inputs_are_unknown_when_a_part_is_missing_or_a_composition_contains_itself()
    {
        var breakdown = new Breakdown(
            [new("bloco", "Bloco", "un", InputKind.Material)],
            new Dictionary<string, IReadOnlyList<CompositionPart>>
            {
                ["10"] = [new("bloco", 2, false), new("20", 3, true)],
                ["20"] = [new("bloco", 5, false)],
                ["30"] = [new("30", 1, true)],
                ["40"] = [new("outro", 1, false)],
            });
        var prices = new PriceTable(new(Reference("a", "2026-11"), [], breakdown));

        Assert.Equal(17m, Assert.Single(prices.InputsOf("10")!).Quantity);
        Assert.All(["30", "40", "50"], code => Assert.Null(prices.InputsOf(code)));
        Assert.Null(Prices.InputsOf("10"));
    }

    [Fact]
    public void Every_published_composition_has_its_inputs() =>
        Assert.All(
            PublishedReferences.Load(PublishedReferences.DefaultDirectory).Tables,
            table => Assert.All(table.Search("", [], int.MaxValue), composition => Assert.NotNull(table.InputsOf(composition.Code))));

    [Fact]
    public void Everything_published_with_the_api_is_fictional() =>
        Assert.All(
            PublishedReferences.Load(PublishedReferences.DefaultDirectory).Tables,
            table => Assert.True(table.Reference.IsFictional));
}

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
    public void Everything_published_with_the_api_is_fictional() =>
        Assert.All(
            PublishedReferences.Load(PublishedReferences.DefaultDirectory).Tables,
            table => Assert.True(table.Reference.IsFictional));
}

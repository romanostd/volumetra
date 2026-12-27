using Volumetra.Budgets;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class CompositionSuggesterTests
{
    private static readonly PriceTable Prices = Table(isFictional: false);

    private static readonly Quantity Area = new("Base", "NetSideArea", Measure.Area, 10, "m²", 10);
    private static readonly Quantity FloorArea = new("Base", "NetArea", Measure.Area, 20, "m²", 20);
    private static readonly Quantity Volume = new("Base", "NetVolume", Measure.Volume, 3, "m³", 3);

    private static PriceTable Table(bool isFictional) => new(new(
        new("r", "SINAPI", "SP", "2026-11", "", "", "", isFictional),
        [
            .. Codes("m²", 10, "103364 103366 103368 103370 103318 101159 87879 104958 87905 87775 96359 87248 87630 94195 92539"),
            .. Codes("m³", 700, "99439 103672 103675"),
            .. Codes("un", 1300, "90842 90843"),
            new("101156", "Sem preço", "m²", null),
        ]));

    private static IEnumerable<Composition> Codes(string unit, decimal cost, string codes) =>
        codes.Split(' ').Select(code => new Composition(code, code, unit, cost));

    private static IReadOnlyList<Suggestion> Suggest(
        string type, string? typeName, Material[] materials, params Quantity[] quantities) =>
        CompositionSuggester.Suggest(
            [new("m", "m", TakeoffCalculator.Calculate([new("e", type, null, typeName, null, materials, quantities)]))], Prices);

    [Theory]
    [InlineData("Bloco cerâmico", 0.14, "103368")]
    [InlineData("BLOCO CERÂMICO 9 cm", 0.09, "103364")]
    [InlineData("Tijolo maciço", 0.11, "101159")]
    [InlineData("Bloco de concreto", 0.14, "103318")]
    [InlineData("Brick, Common", 0.19, "103370")]
    public void Masonry_is_matched_by_material_and_thickness(string material, double thickness, string code)
    {
        var suggestion = Assert.Single(Suggest("IfcWall", null, [new(material, thickness)], Area, Volume));

        Assert.Equal((code, "NetSideArea", 1m), (suggestion.Choice.Composition, suggestion.Choice.Measure, suggestion.Choice.Factor));
        Assert.Equal(material, suggestion.From);
    }

    [Theory]
    [InlineData("IfcWall", "Bloco cerâmico", 0.30)]
    [InlineData("IfcWall", "Concreto celular", 0.20)]
    [InlineData("IfcWall", "Isolamento térmico", 0.10)]
    [InlineData("IfcSlab", "Madeira", 0.14)]
    [InlineData("IfcFurnishingElement", "Bloco cerâmico", 0.14)]
    public void What_has_no_safe_match_or_no_price_stays_without_suggestion(string type, string material, double thickness) =>
        Assert.Empty(Suggest(type, null, [new(material, thickness)], Area, Volume));

    [Fact]
    public void Each_plastered_face_counts_once()
    {
        var suggestions = Suggest(
            "IfcWall", null, [new("Reboco", 0.02), new("Bloco cerâmico", 0.14), new("Reboco", 0.02)], Area);

        Assert.Equal(
            [("103368", 1m), ("87879", 2m), ("104958", 2m)],
            suggestions.Select(suggestion => (suggestion.Choice.Composition, suggestion.Choice.Factor)));
    }

    [Fact]
    public void Facade_plaster_is_not_priced_as_inner_plaster()
    {
        var suggestions = Suggest(
            "IfcWall", null, [new("Reboco externo", 0.025), new("Bloco cerâmico", 0.14), new("Reboco interno", 0.02)], Area);

        Assert.Equal(
            ["103368", "87905", "87775", "87879", "104958"],
            suggestions.Select(suggestion => suggestion.Choice.Composition));
    }

    [Fact]
    public void Concrete_uses_only_its_share_of_the_volume()
    {
        var suggestions = Suggest(
            "IfcSlab", null, [new("Contrapiso", 0.03), new("Concreto moldado no local", 0.12)], FloorArea, Volume);

        Assert.Equal(
            [("87630", "NetArea", 1m), ("103675", "NetVolume", 0.8m)],
            suggestions.Select(s => (s.Choice.Composition, s.Choice.Measure, s.Choice.Factor)));
    }

    [Fact]
    public void Concrete_mixed_with_other_materials_needs_the_thicknesses()
    {
        Assert.Equal("103672", Assert.Single(Suggest("IfcColumn", null, [new("Stahlbeton", null)], Volume)).Choice.Composition);
        Assert.Empty(Suggest("IfcColumn", null, [new("Concreto", null), new("Aço", null)], Volume));
    }

    [Fact]
    public void Wooden_door_is_matched_by_width()
    {
        Quantity Width(double value) => new("Base", "Width", Measure.Length, value, "m", value);

        Assert.Equal("90843", Assert.Single(Suggest("IfcDoor", "Porta de madeira", [], Width(0.8))).Choice.Composition);
        Assert.Empty(Suggest("IfcDoor", "Porta de madeira", [], Width(1.5)));
        Assert.Empty(Suggest("IfcDoor", "Porta de madeira e vidro", [], Width(0.8)));
    }

    [Fact]
    public void Missing_quantity_leaves_no_suggestion() =>
        Assert.Empty(Suggest("IfcWall", null, [new("Bloco cerâmico", 0.14)], Volume));

    [Fact]
    public void Invented_prices_get_no_suggestion() =>
        Assert.Empty(CompositionSuggester.Suggest(
            [new("m", "m", TakeoffCalculator.Calculate(
                [new("e", "IfcWall", null, null, null, [new("Bloco cerâmico", 0.14)], [Area])]))],
            Table(isFictional: true)));
}

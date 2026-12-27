using Volumetra.Models;
using Volumetra.Takeoff;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class TakeoffCalculatorTests
{
    private static readonly string[] AreaNames = ["NetSideArea", "GrossSideArea", "NetArea", "GrossArea", "Area", "CrossSectionArea"];

    private static Quantity Q(string name, double? si, string set = "BaseQuantities")
    {
        var measure = AreaNames.Contains(name) ? Measure.Area
            : name.EndsWith("Volume", StringComparison.Ordinal) ? Measure.Volume
            : name.EndsWith("Weight", StringComparison.Ordinal) ? Measure.Weight
            : Measure.Length;
        return new(set, name, measure, si ?? 1, si is null ? null : "unidade", si);
    }

    private static BuildingElement Element(string type, params Quantity[] quantities) => new("id", type, null, null, null, [], quantities);

    private static TakeoffElement Check(string type, params Quantity[] quantities) =>
        TakeoffCalculator.Calculate([Element(type, quantities)]).Elements[0];

    private static IEnumerable<(string, double)> Used(TakeoffElement element) =>
        element.Quantities.Where(quantity => quantity.Used).Select(quantity => (quantity.Name, quantity.Value));

    private static IEnumerable<QuantityIssue?> Issues(TakeoffElement element) => element.Quantities.Select(quantity => quantity.Issue);

    [Fact]
    public void Of_two_net_volumes_only_the_one_that_fits_in_the_wall_is_used()
    {
        var wall = Check(
            "IfcWallStandardCase",
            Q("Height", 2.53463712153532),
            Q("Length", 22.6),
            Q("Width", 0.54),
            Q("NetVolume", 30932711431.217),
            Q("NetVolume", 25.1098377156085),
            Q("NetSideArea", 57282798.9466982),
            Q("NetSideArea", 48.0210989466982));

        Assert.Equal([("Length", 22.6), ("NetSideArea", 48.0210989466982), ("NetVolume", 25.1098377156085)], Used(wall).Order());
        Assert.Equal(
            [null, null, null, QuantityIssue.ContradictsDimensions, null, QuantityIssue.ContradictsDimensions, null],
            Issues(wall));
    }

    [Fact]
    public void Two_plausible_values_are_both_left_out()
    {
        var wall = Check("IfcWall", Q("NetVolume", 1.25), Q("NetVolume", 1.5));

        Assert.Empty(Used(wall));
        Assert.All(wall.Quantities, quantity => Assert.Equal(QuantityIssue.Ambiguous, quantity.Issue));
    }

    [Fact]
    public void Same_value_recorded_twice_counts_once()
    {
        var takeoff = TakeoffCalculator.Calculate([Element("IfcWall", Q("NetVolume", 1.25), Q("NetVolume", 1.2500000001))]);

        Assert.Equal(new Total("NetVolume", 1.25, "m³", 1), Assert.Single(Assert.Single(takeoff.Lines).Totals));
    }

    [Fact]
    public void Dimension_recorded_with_two_values_refuses_nothing()
    {
        var wall = Check("IfcWall", Q("Length", 1), Q("Length", 9), Q("Height", 1), Q("Width", 1), Q("NetVolume", 5));

        Assert.Equal([("NetVolume", 5)], Used(wall));
    }

    [Fact]
    public void Slab_uses_the_area_that_agrees_with_the_volume()
    {
        var slab = Check(
            "IfcSlab",
            Q("GrossArea", 214.7), Q("NetArea", 448.66), Q("GrossVolume", 64410), Q("NetVolume", 64.41), Q("Width", 0.3));

        Assert.Equal([("GrossArea", 214.7), ("NetVolume", 64.41)], Used(slab));
        Assert.Equal(
            [null, QuantityIssue.ContradictsVolume, QuantityIssue.ContradictsDimensions, null, null], Issues(slab));
    }

    [Fact]
    public void Slab_whose_area_and_volume_contradict_each_other_uses_neither()
    {
        var slab = Check("IfcSlab", Q("NetArea", 10), Q("NetVolume", 50), Q("Width", 0.1));

        Assert.Empty(Used(slab));
        Assert.Equal([QuantityIssue.ContradictsVolume, QuantityIssue.ContradictsDimensions, null], Issues(slab));
    }

    [Fact]
    public void Gross_area_may_exceed_the_net_volume_because_of_openings()
    {
        var slab = Check("IfcSlab", Q("GrossArea", 200), Q("NetVolume", 10), Q("Width", 0.1));

        Assert.Equal([("GrossArea", 200), ("NetVolume", 10)], Used(slab));
    }

    [Theory]
    [InlineData(1.9, true)]
    [InlineData(3.2, false)]
    [InlineData(1.2, false)]
    public void Door_area_must_match_height_and_width(double area, bool isUsed) =>
        Assert.Equal(isUsed, Check("IfcDoor", Q("Height", 2.1), Q("Width", 0.9), Q("Area", area)).Quantities[2].Used);

    [Fact]
    public void Member_volume_must_fit_in_section_and_length()
    {
        var member = Check(
            "IfcMember", Q("Length", 0.05), Q("CrossSectionArea", 0.7), Q("GrossVolume", 35), Q("NetVolume", 0.035));

        Assert.Equal([("Length", 0.05), ("NetVolume", 0.035)], Used(member));
        Assert.Equal(QuantityIssue.ContradictsDimensions, member.Quantities[2].Issue);
    }

    [Fact]
    public void Value_without_unit_or_not_positive_is_left_out()
    {
        var beam = Check("IfcBeam", Q("NetVolume", null), Q("GrossVolume", 0), Q("Length", 3));

        Assert.Equal([("Length", 3)], Used(beam));
        Assert.Equal([QuantityIssue.NoUnit, QuantityIssue.NotPositive, null], Issues(beam));
    }

    [Fact]
    public void Set_that_is_not_from_the_standard_is_ignored_when_there_is_one_that_is()
    {
        var beam = Check("IfcBeam", Q("NetVolume", 7, "Do fabricante"), Q("NetVolume", 1, "Qto_BeamBaseQuantities"));

        Assert.Equal([("NetVolume", 1)], Used(beam));
        Assert.Null(beam.Quantities[0].Issue);
    }

    [Fact]
    public void Whole_is_not_added_to_its_parts()
    {
        var takeoff = TakeoffCalculator.Calculate(
        [
            Element("IfcRoof", Q("NetArea", 50), Q("GrossWeight", 900)) with { GlobalId = "roof" },
            Element("IfcSlab", Q("NetArea", 25)) with { GlobalId = "a", PartOf = "roof" },
            Element("IfcSlab", Q("NetArea", 25)) with { GlobalId = "b", PartOf = "roof" },
        ]);

        var roof = takeoff.Elements[0];
        Assert.True(roof.MeasuredInParts);
        Assert.Equal([("GrossWeight", 900)], Used(roof));
        Assert.Equal(QuantityIssue.CountedInParts, roof.Quantities[0].Issue);
        Assert.Equal(50, takeoff.Lines.SelectMany(line => line.Totals).Where(total => total.Unit == "m²").Sum(total => total.Value));
    }

    [Fact]
    public void Whole_that_contains_itself_does_not_hang() =>
        Assert.Equal(2, TakeoffCalculator.Calculate(
        [
            Element("IfcRoof", Q("NetArea", 1)) with { GlobalId = "a", PartOf = "b" },
            Element("IfcRoof", Q("NetArea", 1)) with { GlobalId = "b", PartOf = "a" },
        ]).Elements.Count);

    [Fact]
    public void Same_volume_in_parts_of_different_classes_is_not_added_up()
    {
        var volume = Q("NetVolume", 2.6867523297179);
        var takeoff = TakeoffCalculator.Calculate(
        [
            Element("IfcStairFlight", volume) with { GlobalId = "run", PartOf = "stair" },
            Element("IfcMember", volume) with { GlobalId = "stringer 1", PartOf = "stair" },
            Element("IfcMember", volume) with { GlobalId = "stringer 2", PartOf = "stair" },
            Element("IfcMember", Q("NetVolume", 1)) with { GlobalId = "twin 1", PartOf = "other" },
            Element("IfcMember", Q("NetVolume", 1)) with { GlobalId = "twin 2", PartOf = "other" },
        ]);

        Assert.All(takeoff.Elements.Take(3), part => Assert.Equal(QuantityIssue.RepeatedInParts, part.Quantities[0].Issue));
        Assert.Equal(new Total("NetVolume", 2, "m³", 2), Assert.Single(takeoff.Lines.SelectMany(line => line.Totals)));
    }

    [Fact]
    public void Lines_join_what_has_the_same_class_type_and_material()
    {
        Material[] brick = [new("Tijolo", 0.15)];
        var takeoff = TakeoffCalculator.Calculate(
        [
            Element("IfcWallStandardCase", Q("NetVolume", 1)) with { GlobalId = "a", TypeName = "15 cm", Materials = brick },
            Element("IfcWall") with { GlobalId = "b", TypeName = "15 cm", Materials = [new("Tijolo", 0.15)] },
            Element("IfcWall", Q("GrossVolume", 3)) with { GlobalId = "c", TypeName = "15 cm", Materials = brick },
            Element("IfcWall", Q("NetVolume", 1)) with { GlobalId = "d", TypeName = "20 cm", Materials = brick },
        ]);

        Assert.Equal([["a", "b", "c"], ["d"]], takeoff.Lines.Select(line => line.ElementIds));
        Assert.Equal(
            [new Total("GrossVolume", 3, "m³", 1), new Total("NetVolume", 1, "m³", 1)], takeoff.Lines[0].Totals);
    }

    [Fact]
    public void Line_keeps_its_id_when_its_elements_change()
    {
        static BuildingElement Wall(string id, string type) => new(id, "IfcWall", null, type, null, [], []);

        var before = TakeoffCalculator.Calculate([Wall("a", "15 cm"), Wall("b", "20 cm")]).Lines;
        var after = TakeoffCalculator.Calculate([Wall("c", "20 cm")]).Lines;

        Assert.NotEqual(before[0].Id, before[1].Id);
        Assert.Equal(before.Single(line => line.TypeName == "20 cm").Id, Assert.Single(after).Id);
    }
}

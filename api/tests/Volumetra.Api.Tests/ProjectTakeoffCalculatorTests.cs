using Volumetra.Models;
using Volumetra.Takeoff;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class ProjectTakeoffCalculatorTests
{
    private static BuildingElement Column(string globalId, params double[] volumes) => new(
        globalId, "IfcColumn", null, "Pilar 20x20", null, [],
        [.. volumes.Select(volume => new Quantity("BaseQuantities", "NetVolume", Measure.Volume, volume, "m³", volume))]);

    private static ModelElements Model(string id, params BuildingElement[] elements) => new(id, $"{id}.ifc", elements);

    private static double Volume(ProjectTakeoff takeoff) => takeoff.Models
        .SelectMany(model => model.Takeoff.Lines)
        .SelectMany(line => line.Totals)
        .Sum(total => total.Value);

    [Fact]
    public void Element_present_in_two_models_counts_once_and_is_reported()
    {
        var takeoff = ProjectTakeoffCalculator.Calculate(
            [Model("architecture", Column("a", 1), Column("b", 2)), Model("structure", Column("b", 2), Column("c", 4))],
            countRepetitions: false);

        Assert.Equal(7, Volume(takeoff));
        var repetition = Assert.Single(takeoff.Repetitions);
        Assert.Equal(("b", "architecture", false), (repetition.GlobalId, repetition.CountedIn, repetition.HasDifferentQuantities));
        Assert.Equal(["structure"], repetition.RepeatedIn);
        var repeated = takeoff.Models[1].Takeoff.Elements.Single(element => element.GlobalId == "b");
        Assert.Equal(QuantityIssue.CountedInAnotherModel, Assert.Single(repeated.Quantities).Issue);
        Assert.Equal(["c"], takeoff.Models[1].Takeoff.Lines.SelectMany(line => line.ElementIds));
    }

    [Fact]
    public void Model_that_records_the_quantity_is_the_one_that_counts()
    {
        var takeoff = ProjectTakeoffCalculator.Calculate(
            [Model("architecture", Column("a")), Model("structure", Column("a", 3))], countRepetitions: false);

        Assert.Equal("structure", Assert.Single(takeoff.Repetitions).CountedIn);
        Assert.Equal(3, Volume(takeoff));
        Assert.Empty(takeoff.Models[0].Takeoff.Lines);
    }

    [Fact]
    public void Different_quantities_for_the_same_element_are_pointed_out()
    {
        var takeoff = ProjectTakeoffCalculator.Calculate(
            [Model("architecture", Column("a", 1)), Model("structure", Column("a", 1.5))], countRepetitions: false);

        Assert.True(Assert.Single(takeoff.Repetitions).HasDifferentQuantities);
        Assert.Equal(1, Volume(takeoff));
    }

    [Fact]
    public void Whoever_says_the_pieces_are_different_gets_all_of_them_counted()
    {
        var takeoff = ProjectTakeoffCalculator.Calculate(
            [Model("tower a", Column("a", 1)), Model("tower b", Column("a", 1))], countRepetitions: true);

        Assert.Equal(2, Volume(takeoff));
        Assert.Single(takeoff.Repetitions);
    }

    [Fact]
    public void Whole_stays_out_of_the_total_when_its_parts_are_counted_in_another_model()
    {
        var part = Column("part", 5) with { PartOf = "whole" };
        var takeoff = ProjectTakeoffCalculator.Calculate(
            [Model("architecture", part), Model("structure", part, Column("whole", 5))], countRepetitions: false);

        Assert.Equal(5, Volume(takeoff));
    }
}

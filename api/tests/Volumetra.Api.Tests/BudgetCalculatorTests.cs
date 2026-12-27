using Volumetra.Budgets;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class BudgetCalculatorTests
{
    private static readonly PriceTable Prices = new(new(
        new("r", "Teste", "SP", "2026-12", "", "", "", true),
        [
            new("PAREDE", "Parede", "m²", 10.05m),
            new("CENTAVO", "Centavo", "m²", 0.01m),
            new("PORTA", "Porta", "un", 100m),
            new("SEM-PRECO", "Sem preço", "m²", null),
        ]));

    private static BuildingElement Wall(string id, double? area) => new(
        id, "IfcWall", null, "15 cm", null, [],
        area is null ? [] : [new("BaseQuantities", "NetSideArea", Measure.Area, area.Value * 1e6, "mm²", area)]);

    private static Budget Calculate(
        string composition, string measure, decimal factor, params BuildingElement[] elements)
    {
        var model = Model("m", elements);
        return BudgetCalculator.Calculate(
            [model], Prices, [new("m", model.Takeoff.Lines[0].Id, composition, measure, factor)]);
    }

    private static ModelTakeoffEntry Model(string id, params BuildingElement[] elements) =>
        new(id, id, TakeoffCalculator.Calculate(elements));

    [Fact]
    public void Total_is_the_shown_quantity_times_the_unit_cost()
    {
        var budget = Calculate("PAREDE", "NetSideArea", 2, Wall("a", 1.111), Wall("b", 2.222));

        var item = Assert.Single(budget.Items);
        Assert.Equal(6.67m, item.Quantity);
        Assert.Equal(67.03m, item.Total);
        Assert.Equal(67.03m, budget.Total);
        Assert.Equal(new Dictionary<string, decimal> { ["a"] = 22.34m, ["b"] = 44.69m }, item.ElementCosts);
        Assert.Equal(new Dictionary<string, decimal> { ["a"] = 2.222m, ["b"] = 4.444m }, item.ElementQuantities);
    }

    [Fact]
    public void Only_element_of_a_line_costs_the_same_as_the_line()
    {
        var budget = Calculate("PAREDE", "NetSideArea", 1, Wall("a", 1.114));

        Assert.Equal(11.16m, budget.Total);
        Assert.Equal(budget.Total, budget.Items[0].ElementCosts["a"]);
    }

    [Fact]
    public void Half_a_cent_rounds_up() =>
        Assert.Equal(0.01m, Calculate("CENTAVO", "NetSideArea", 1, Wall("a", 0.5)).Total);

    [Fact]
    public void Element_without_quantity_is_reported_and_has_no_cost()
    {
        var budget = Calculate("PAREDE", "NetSideArea", 1, Wall("a", 1), Wall("b", null));

        var item = Assert.Single(budget.Items);
        Assert.Equal((2, 1), (item.Elements, item.MeasuredElements));
        Assert.Equal(["a"], item.ElementCosts.Keys);
        Assert.Equal((1, 2), (budget.CostedElements, budget.Elements));
    }

    [Theory]
    [InlineData("SEM-PRECO", 1d, CostIssue.NoPrice)]
    [InlineData("OUTRA", 1d, CostIssue.NotInReference)]
    [InlineData("PAREDE", null, CostIssue.NoQuantity)]
    [InlineData("PAREDE", 1e300, CostIssue.OutOfRange)]
    public void What_cannot_be_priced_has_a_reason_instead_of_zero(string composition, double? area, CostIssue issue)
    {
        var budget = Calculate(composition, "NetSideArea", 1, Wall("a", area));

        var item = Assert.Single(budget.Items);
        Assert.Equal(issue, item.Issue);
        Assert.Null(item.Total);
        Assert.Empty(item.ElementCosts);
        Assert.Equal(0, budget.CostedElements);
    }

    [Fact]
    public void Doors_are_counted_even_without_quantities()
    {
        var budget = Calculate("PORTA", "Count", 1, Wall("a", null), Wall("b", null));

        Assert.Equal((2m, 200m, 2), (budget.Items[0].Quantity, budget.Total, budget.CostedElements));
    }

    [Fact]
    public void Element_with_two_compositions_is_covered_once()
    {
        var model = Model("m", Wall("a", 1));
        var line = model.Takeoff.Lines[0].Id;

        var budget = BudgetCalculator.Calculate(
            [model],
            Prices,
            [new("m", line, "PAREDE", "NetSideArea", 1), new("m", line, "CENTAVO", "NetSideArea", 1)]);

        Assert.Equal((10.06m, 1), (budget.Total, budget.CostedElements));
    }

    [Fact]
    public void Equal_lines_of_two_models_are_priced_apart()
    {
        var first = Model("a", Wall("w", 1));
        var second = Model("b", Wall("w", 2));
        var line = first.Takeoff.Lines[0].Id;

        var one = BudgetCalculator.Calculate([first, second], Prices, [new("b", line, "PAREDE", "NetSideArea", 1)]);
        var both = BudgetCalculator.Calculate(
            [first, second],
            Prices,
            [new("a", line, "PAREDE", "NetSideArea", 1), new("b", line, "PAREDE", "NetSideArea", 1)]);

        Assert.Equal((20.10m, 1, 2), (one.Total, one.CostedElements, one.Elements));
        Assert.Equal((30.15m, 2, 2), (both.Total, both.CostedElements, both.Elements));
    }

    [Fact]
    public void Choice_whose_line_is_gone_is_reported_instead_of_vanishing()
    {
        var budget = BudgetCalculator.Calculate(
            [Model("a", Wall("w", 1))], Prices, [new("removed", "line", "PAREDE", "NetSideArea", 1)]);

        var item = Assert.Single(budget.Items);
        Assert.Equal((CostIssue.LineGone, "Parede", 0m), (item.Issue, item.Description, budget.Total));
    }
}

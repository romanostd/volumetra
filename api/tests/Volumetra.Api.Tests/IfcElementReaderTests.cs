using Volumetra.Models;
using Volumetra.Models.Ifc;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class IfcElementReaderTests
{
    private static IfcContent Read(byte[] ifc, string schema = "IFC4") =>
        IfcElementReader.Read(new MemoryStream(ifc), schema, ifc.Length);

    private static BuildingElement Element(IfcContent content, string globalId) =>
        content.Elements.Single(element => element.GlobalId == globalId);

    [Fact]
    public void Wall_has_identity_and_quantities_in_the_units_of_the_file()
    {
        var content = Read(Ifcs.Sample);
        var wall = Element(content, Ifcs.WallId);

        Assert.Equal(0, content.Problems);
        Assert.Equal("IfcWall", wall.Type);
        Assert.Equal("house - outer wall - house right front", wall.Name);
        Assert.Equal(
            [
                ("NetVolume", 1.2692649352635803, "m³"),
                ("Width", 200, "mm"),
                ("Length", 1800, "mm"),
                ("NetSideArea", 6.346324676317878, "m²"),
            ],
            wall.Quantities.Select(q => (q.Name, q.Value, q.Unit)));
    }

    [Fact]
    public void Element_without_recorded_quantity_has_an_empty_list() =>
        Assert.Empty(Element(Read(Ifcs.Sample), Ifcs.RoofId).Quantities);

    [Fact]
    public void Quantity_recorded_twice_with_different_values_is_marked_and_keeps_both()
    {
        var content = Read(Ifcs.With("""
            #1=IFCWALL('1AQAupaRP1txwK1AGiN61V',$,'Parede',$,$,$,$,$,$);
            #2=IFCQUANTITYLENGTH('Length',$,$,1800.,$);
            #3=IFCQUANTITYVOLUME('NetVolume',$,$,1269264935.,$);
            #4=IFCQUANTITYVOLUME('NetVolume',$,$,1.25,$);
            #5=IFCELEMENTQUANTITY('0AQAupaRP1txwK1AGiN61V',$,'BaseQuantities',$,$,(#2,#3,#4));
            #6=IFCRELDEFINESBYPROPERTIES('2AQAupaRP1txwK1AGiN61V',$,$,$,(#1),#5);
            """));

        Assert.Equal(
            [("Length", 1800, false), ("NetVolume", 1269264935, true), ("NetVolume", 1.25, true)],
            Element(content, Ifcs.WallId).Quantities.Select(q => (q.Name, q.Value, q.Conflicting)));
    }

    [Theory]
    [InlineData("#2=IFCQUANTITYLENGTH('Length',$,$,.T.,$);")] // valor de tipo errado
    [InlineData("#2=IFCWALL('1AQAupaRP1txwK1AGiN61V',$,'Outra',$,$,$,$,$,$);")] // GlobalId repetido
    [InlineData("#2=IFCWALL($,$,'Sem id',$,$,$,$,$,$);")]
    public void What_could_not_be_read_is_counted_instead_of_ignored(string statement)
    {
        var content = Read(Ifcs.With($"#1=IFCWALL('1AQAupaRP1txwK1AGiN61V',$,'Parede',$,$,$,$,$,$);\n{statement}"));

        Assert.Equal("Parede", Assert.Single(content.Elements).Name);
        Assert.Equal(1, content.Problems);
    }

    [Theory]
    [InlineData("IFC2X3", "#1=IFCWALL('1AQAupaRP1txwK1AGiN61V',$,'Parede',$,$,$,$,$);")]
    [InlineData("IFC4X3_ADD2", "#1=IFCWALL('1AQAupaRP1txwK1AGiN61V',$,'Parede',$,$,$,$,$,$);")]
    public void Other_supported_schemas_are_read(string schema, string wall) =>
        Assert.Single(Read(Ifcs.With(wall, schema), schema).Elements);
}

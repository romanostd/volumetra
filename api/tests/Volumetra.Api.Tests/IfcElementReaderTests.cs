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
    public void Quantities_are_converted_with_their_own_unit_or_the_one_of_the_project()
    {
        var content = Read(Ifcs.With("""
            #1=IFCWALL('1AQAupaRP1txwK1AGiN61V',$,'Parede',$,$,$,$,$,$);
            #2=IFCQUANTITYLENGTH('Length',$,$,1800.,$);
            #3=IFCQUANTITYLENGTH('Height',$,#12,10.,$);
            #4=IFCQUANTITYAREA('NetSideArea',$,$,2000000.,$);
            #5=IFCQUANTITYWEIGHT('NetWeight',$,$,30.,$);
            #6=IFCQUANTITYVOLUME('NetVolume',$,$,3.,$);
            #7=IFCELEMENTQUANTITY('0AQAupaRP1txwK1AGiN61V',$,'BaseQuantities',$,$,(#2,#3,#4,#5,#6));
            #8=IFCRELDEFINESBYPROPERTIES('2AQAupaRP1txwK1AGiN61V',$,$,$,(#1),#7);
            #10=IFCSIUNIT(*,.LENGTHUNIT.,.MILLI.,.METRE.);
            #11=IFCMEASUREWITHUNIT(IFCLENGTHMEASURE(304.8),#10);
            #12=IFCCONVERSIONBASEDUNIT(#13,.LENGTHUNIT.,'FOOT',#11);
            #13=IFCDIMENSIONALEXPONENTS(1,0,0,0,0,0,0);
            #14=IFCSIUNIT(*,.AREAUNIT.,.MILLI.,.SQUARE_METRE.);
            #15=IFCSIUNIT(*,.MASSUNIT.,.KILO.,.GRAM.);
            #16=IFCUNITASSIGNMENT((#10,#14,#15));
            """));

        Assert.Equal(0, content.Problems);
        var values = Element(content, Ifcs.WallId).Quantities.ToDictionary(q => q.Name, q => q.SiValue);
        Assert.Equal(1.8, values["Length"]!.Value, 9);
        Assert.Equal(3.048, values["Height"]!.Value, 9);
        Assert.Equal(2, values["NetSideArea"]!.Value, 9);
        Assert.Equal(30, values["NetWeight"]!.Value, 9);
        Assert.Null(values["NetVolume"]); // o projeto não declara unidade de volume
    }

    private const string Unit = "#90=IFCSIUNIT(*,.LENGTHUNIT.,.MILLI.,.METRE.);\n#91=IFCUNITASSIGNMENT((#90));\n";
    private const string Bricks = "#50=IFCMATERIAL('Tijolo',$,$);\n#51=IFCMATERIAL('Reboco',$,$);\n";

    [Theory]
    [InlineData("#60=IFCMATERIALLIST((#50,#51,#50));", "Tijolo; Reboco")]
    [InlineData(
        "#60=IFCMATERIALLAYERSETUSAGE(#61,.AXIS2.,.POSITIVE.,0.,$);\n#61=IFCMATERIALLAYERSET((#62,#63,#64,#62),$,$);\n"
        + "#62=IFCMATERIALLAYER(#51,20.,$,$,$,$,$);\n#63=IFCMATERIALLAYER(#50,140.,$,$,$,$,$);\n#64=IFCMATERIALLAYER($,30.,.T.,$,$,$,$);",
        "Reboco 0.02; Tijolo 0.14; Reboco 0.02")]
    [InlineData("#60=IFCMATERIALPROFILESET($,$,(#61),$);\n#61=IFCMATERIALPROFILE($,$,#50,$,$,$);", "Tijolo")]
    [InlineData("#60=IFCMATERIALCONSTITUENTSET($,$,(#61));\n#61=IFCMATERIALCONSTITUENT($,$,#51,$,$);", "Reboco")]
    public void Every_way_of_describing_material_becomes_a_list(string materials, string expected)
    {
        var content = Read(Ifcs.With($"""
            {Unit}{Bricks}{materials}
            #1=IFCWALL('1AQAupaRP1txwK1AGiN61V',$,'Parede',$,$,$,$,$,$);
            #2=IFCRELASSOCIATESMATERIAL('0AQAupaRP1txwK1AGiN61V',$,$,$,(#1),#60);
            """));

        Assert.Equal(0, content.Problems);
        Assert.Equal(expected, string.Join("; ", Element(content, Ifcs.WallId).Materials.Select(
            material => FormattableString.Invariant($"{material.Name} {material.Thickness}").Trim())));
    }

    [Fact]
    public void Type_gives_its_name_and_the_material_the_element_does_not_declare()
    {
        var content = Read(Ifcs.With($"""
            {Bricks}
            #1=IFCWALL('1AQAupaRP1txwK1AGiN61V',$,'Parede',$,$,$,$,$,$);
            #2=IFCWALLTYPE('0AQAupaRP1txwK1AGiN61V',$,'Parede 15 cm',$,$,$,$,$,$,.STANDARD.);
            #3=IFCRELDEFINESBYTYPE('2AQAupaRP1txwK1AGiN61V',$,$,$,(#1),#2);
            #4=IFCRELASSOCIATESMATERIAL('3AQAupaRP1txwK1AGiN61V',$,$,$,(#2),#50);
            """));
        var wall = Element(content, Ifcs.WallId);

        Assert.Equal("Parede 15 cm", wall.TypeName);
        Assert.Equal([new Material("Tijolo", null)], wall.Materials);
    }

    [Fact]
    public void Part_knows_the_whole_it_belongs_to()
    {
        var elements = Read(Ifcs.Sample).Elements;

        Assert.Equal(2, elements.Count(element => element.Type == "IfcSlab" && element.PartOf == Ifcs.RoofId));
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

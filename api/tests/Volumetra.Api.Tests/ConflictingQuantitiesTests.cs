using Microsoft.AspNetCore.Mvc.Testing;
using Volumetra.Models;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class ConflictingQuantitiesTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Ifc = """
        ISO-10303-21;
        HEADER;
        FILE_DESCRIPTION((''),'2;1');
        FILE_NAME('','',(''),(''),'','','');
        FILE_SCHEMA(('IFC4'));
        ENDSEC;
        DATA;
        #1=IFCWALL('1AQAupaRP1txwK1AGiN61V',$,'Parede',$,$,$,$,$,$);
        #2=IFCQUANTITYLENGTH('Length',$,$,1800.,$);
        #3=IFCQUANTITYVOLUME('NetVolume',$,$,1269264935.,$);
        #4=IFCQUANTITYVOLUME('NetVolume',$,$,1.25,$);
        #5=IFCELEMENTQUANTITY('0AQAupaRP1txwK1AGiN61V',$,'BaseQuantities',$,$,(#2,#3,#4));
        #6=IFCRELDEFINESBYPROPERTIES('2AQAupaRP1txwK1AGiN61V',$,$,$,(#1),#5);
        ENDSEC;
        END-ISO-10303-21;
        """;

    [Fact]
    public async Task Quantity_recorded_twice_with_different_values_is_marked_and_keeps_both()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.ifc"); // o xBIM escolhe o leitor pela extensão
        await File.WriteAllTextAsync(path, Ifc, TestContext.Current.CancellationToken);
        await using var app = factory.WithWebHostBuilder(host => host.UseSetting("Model:Path", path));
        using var client = app.CreateClient();

        var wall = await client.GetFromJsonAsync<BuildingElement>(
            "/api/elements/1AQAupaRP1txwK1AGiN61V", TestContext.Current.CancellationToken);
        File.Delete(path);

        Assert.Equal(
            [("Length", 1800, false), ("NetVolume", 1269264935, true), ("NetVolume", 1.25, true)],
            wall!.Quantities.Select(q => (q.Name, q.Value, q.Conflicting)));
    }
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class ElementsEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string WallId = "1AQAupaRP1txwK1AGiN61V";
    private const string RoofId = "2iPwJwpPDCSgMheXwk9cBT";

    private readonly HttpClient _client = factory.CreateClient();
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Wall_returns_identity_and_quantities_in_the_units_of_the_file()
    {
        var wall = await _client.GetFromJsonAsync<BuildingElement>($"/api/elements/{WallId}", Cancellation);

        Assert.NotNull(wall);
        Assert.Equal(WallId, wall.GlobalId);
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
    public async Task Element_without_recorded_quantity_returns_an_empty_list()
    {
        var roof = await _client.GetFromJsonAsync<BuildingElement>($"/api/elements/{RoofId}", Cancellation);

        Assert.NotNull(roof);
        Assert.Empty(roof.Quantities);
    }

    [Fact]
    public async Task Unknown_or_differently_cased_id_returns_problem_details()
    {
        var response = await _client.GetAsync($"/api/elements/{WallId.ToLowerInvariant()}", Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Cancellation);
        Assert.Equal("Elemento não encontrado", problem?.Title);
    }
}

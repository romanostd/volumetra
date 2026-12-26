using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class CorsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("https://site.example", true)]
    [InlineData("https://outro.example", false)]
    public async Task Only_configured_origins_may_read_the_api(string origin, bool allowed)
    {
        await using var app = factory.WithWebHostBuilder(
            host => host.UseSetting("Cors:AllowedOrigins:0", "https://site.example"));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", origin);

        using var response = await client.GetAsync("/api/elements", TestContext.Current.CancellationToken);

        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}

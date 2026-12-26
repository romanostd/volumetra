using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class HealthTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string UnreachableDatabase = "Host=localhost;Port=1;Timeout=2";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ready_when_postgres_answers()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();
        await postgres.StartAsync(Cancellation);

        Assert.Equal(HttpStatusCode.OK, await Status("/health/ready", postgres.GetConnectionString()));
    }

    [Fact]
    public async Task Without_postgres_it_is_alive_but_not_ready()
    {
        Assert.Equal(HttpStatusCode.ServiceUnavailable, await Status("/health/ready", UnreachableDatabase));
        Assert.Equal(HttpStatusCode.OK, await Status("/health/live", UnreachableDatabase));
    }

    private async Task<HttpStatusCode> Status(string path, string connectionString)
    {
        await using var app = factory.WithWebHostBuilder(
            host => host.UseSetting("ConnectionStrings:Database", connectionString));
        using var client = app.CreateClient();
        using var response = await client.GetAsync(path, Cancellation);
        return response.StatusCode;
    }
}

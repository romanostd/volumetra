using System.Net.Http.Headers;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;
using Volumetra.Models.Importing;
using Volumetra.Models.Projects;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();
    private readonly WebApplicationFactory<Program> _factory = new();

    public async ValueTask InitializeAsync() => await _postgres.StartAsync();

    public async ValueTask DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    public async Task<string> CreateDatabaseAsync()
    {
        var name = $"test_{Guid.NewGuid():N}";
        await ExecuteAsync(_postgres.GetConnectionString(), $"CREATE DATABASE {name}");
        return new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString()) { Database = name }.ConnectionString;
    }

    public WebApplicationFactory<Program> Start(string database, params (string Key, string Value)[] settings) =>
        _factory.WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:Database", database);
            foreach (var (key, value) in settings)
            {
                host.UseSetting(key, value);
            }
        });

    public static async Task<int> ExecuteAsync(string database, string sql)
    {
        await using var source = NpgsqlDataSource.Create(database);
        await using var command = source.CreateCommand(sql);
        return await command.ExecuteNonQueryAsync();
    }

    public static async Task<T?> ScalarAsync<T>(string database, string sql)
    {
        await using var source = NpgsqlDataSource.Create(database);
        await using var command = source.CreateCommand(sql);
        return (T?)await command.ExecuteScalarAsync();
    }

    public static HttpClient ClientFor(WebApplicationFactory<Program> app, Guid visitor)
    {
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Visitor", visitor.ToString());
        return client;
    }

    public static HttpClient ClientFrom(WebApplicationFactory<Program> app, string address, Guid? visitor = null)
    {
        var client = ClientFor(app, visitor ?? Guid.NewGuid());
        client.DefaultRequestHeaders.Add("CF-Connecting-IP", address);
        return client;
    }

    public static MultipartFormDataContent Form(byte[] gzip, string name = "casa.ifc")
    {
        var file = new ByteArrayContent(gzip);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/gzip");
        return new() { { file, "file", name } };
    }

    public static Task<HttpResponseMessage> Post(HttpClient client, byte[] ifc) =>
        client.PostAsync("/api/imports", Form(Ifcs.Gzip(ifc)), TestContext.Current.CancellationToken);

    public static async Task<ImportView> Send(HttpClient client, byte[] ifc)
    {
        using var response = await Post(client, ifc);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ImportView>(TestContext.Current.CancellationToken))!;
    }

    public static async Task<ProjectView> SaveProject(HttpClient client, Guid id, params Guid[] models)
    {
        using var response = await client.PutAsJsonAsync(
            $"/api/projects/{id}", new ProjectDefinition("Casa", models, false), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProjectView>(TestContext.Current.CancellationToken))!;
    }

    public static async Task<ImportView> Finished(HttpClient client, Guid id)
    {
        await using var stream = await client.GetStreamAsync($"/api/imports/{id}/events", TestContext.Current.CancellationToken);
        var events = SseParser.Create(stream, (_, data) => JsonSerializer.Deserialize<ImportView>(data, JsonSerializerOptions.Web)!);
        ImportView? last = null;
        await foreach (var item in events.EnumerateAsync(TestContext.Current.CancellationToken))
        {
            last = item.Data;
        }

        Assert.NotNull(last);
        return last;
    }

    public static async Task Eventually(Func<Task<bool>> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (!await condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "A condição não foi atingida em 30 segundos.");
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }
    }
}

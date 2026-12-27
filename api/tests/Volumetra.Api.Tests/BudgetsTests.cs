using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Volumetra.Budgets;
using Volumetra.Costs;
using Xunit;
using static Volumetra.Api.Tests.ApiFixture;

namespace Volumetra.Api.Tests;

public sealed class BudgetsTests(ApiFixture api) : IClassFixture<ApiFixture>, IDisposable
{
    private const string October = "teste-sp-2026-10";
    private const string November = "teste-sp-2026-11";

    private readonly DirectoryInfo _references = Directory.CreateTempSubdirectory();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => _references.Delete(recursive: true);

    [Fact]
    public async Task Chosen_compositions_survive_a_restart_and_can_be_changed_and_removed()
    {
        var database = await api.CreateDatabaseAsync();
        var visitor = Guid.NewGuid();
        Publish(October, wall: 100);
        string path;
        await using (var app = Start(database))
        {
            using var client = ClientFor(app, visitor);
            path = await Import(client);
            var empty = await client.GetFromJsonAsync<Budget>(path, Cancellation);
            Assert.Equal((0, 0m, 12), (empty!.Items.Count, empty.Total, empty.Elements));

            await Put(client, path, new(Ifcs.WallId, "PAREDE", "NetSideArea", 1));
            await Put(client, path, new(Ifcs.WallId, "PAREDE", "NetSideArea", 2));
        }

        await using var restarted = Start(database);
        using var again = ClientFor(restarted, visitor);
        var item = Assert.Single((await again.GetFromJsonAsync<Budget>(path, Cancellation))!.Items);
        Assert.Equal((2m, 12.69m, 1269m), (item.Factor, item.Quantity, item.Total));

        using var removed = await again.DeleteAsync($"{path}/items?line={Ifcs.WallId}&composition=PAREDE", Cancellation);
        Assert.Empty((await removed.Content.ReadFromJsonAsync<Budget>(Cancellation))!.Items);
    }

    [Fact]
    public async Task Newer_prices_do_not_change_a_budget_until_the_person_asks()
    {
        var database = await api.CreateDatabaseAsync();
        var visitor = Guid.NewGuid();
        Publish(October, wall: 100);
        string path;
        await using (var app = Start(database))
        {
            using var client = ClientFor(app, visitor);
            path = await Import(client);
            await Put(client, path, new(Ifcs.WallId, "PAREDE", "NetSideArea", 1));
        }

        Publish(November, wall: 200);
        await using var updated = Start(database);
        using var again = ClientFor(updated, visitor);
        var references = await again.GetFromJsonAsync<List<CostReference>>("/api/cost-references", Cancellation);
        var before = await again.GetFromJsonAsync<Budget>(path, Cancellation);
        using var response = await again.PutAsJsonAsync($"{path}/reference", new ReferenceChoice(November), Cancellation);
        var after = await response.Content.ReadFromJsonAsync<Budget>(Cancellation);

        Assert.Equal([November, October], references!.Select(reference => reference.Id));
        Assert.Equal((October, 635m), (before!.Reference.Id, before.Total));
        Assert.Equal((November, 1270m), (after!.Reference.Id, after.Total));
    }

    [Fact]
    public async Task What_does_not_fit_the_line_is_refused()
    {
        Publish(October, wall: 100);
        await using var app = Start(await api.CreateDatabaseAsync());
        using var client = ClientFor(app, Guid.NewGuid());
        var path = await Import(client);

        await Refused("unknown-composition", new(Ifcs.WallId, "OUTRA", "NetSideArea", 1));
        await Refused("unknown-line", new("outra", "PAREDE", "NetSideArea", 1));
        await Refused("wrong-measure", new(Ifcs.WallId, "PAREDE", "NetVolume", 1));
        await Refused("wrong-factor", new(Ifcs.WallId, "PAREDE", "NetSideArea", 0));
        using var reference = await client.PutAsJsonAsync($"{path}/reference", new ReferenceChoice("outra"), Cancellation);
        Assert.Equal("unknown-reference", await Code(reference));

        async Task Refused(string code, BudgetChoice choice)
        {
            using var response = await client.PutAsJsonAsync($"{path}/items", choice, Cancellation);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            Assert.Equal(code, await Code(response));
        }
    }

    [Fact]
    public async Task Budget_belongs_to_whoever_sent_the_file_and_goes_away_with_it()
    {
        Publish(October, wall: 100);
        var database = await api.CreateDatabaseAsync();
        await using var app = Start(database);
        using var owner = ClientFor(app, Guid.NewGuid());
        using var other = ClientFor(app, Guid.NewGuid());
        var path = await Import(owner);
        await Put(owner, path, new(Ifcs.WallId, "PAREDE", "NetSideArea", 1));

        using var read = await other.GetAsync(path, Cancellation);
        using var written = await other.PutAsJsonAsync(
            $"{path}/items", new BudgetChoice(Ifcs.WallId, "PAREDE", "NetSideArea", 5), Cancellation);
        await ExecuteAsync(database, "DELETE FROM models.imports");

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (read.StatusCode, written.StatusCode));
        Assert.Equal(0, await ScalarAsync<long>(database, "SELECT count(*) FROM budgets.items"));
    }

    [Fact]
    public async Task Uploaded_prices_are_seen_only_by_whoever_sent_them()
    {
        Publish(October, wall: 100);
        await using var app = Start(await api.CreateDatabaseAsync());
        using var owner = ClientFor(app, Guid.NewGuid());
        using var other = ClientFor(app, Guid.NewGuid());
        var path = await Import(owner);

        var first = await SendPrices(owner, Sinapi.Workbook(firstCost: "100"));
        var again = await SendPrices(owner, Sinapi.Monthly(Sinapi.Workbook(firstCost: "200")));
        await Put(owner, path, new(Ifcs.WallId, "101", "NetSideArea", 1));
        var budget = await owner.GetFromJsonAsync<Budget>(path, Cancellation);
        using var hidden = await other.GetAsync($"/api/cost-references/{first.Id}/compositions", Cancellation);

        Assert.Equal(first, again);
        Assert.Equal((first.Id, 1270m), (budget!.Reference.Id, budget.Total));
        Assert.Equal([first.Id, October], (await References(owner)).Select(reference => reference.Id));
        Assert.Equal([October], (await References(other)).Select(reference => reference.Id));
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
    }

    [Fact]
    public async Task Upload_of_prices_is_limited_and_refuses_other_files()
    {
        Publish(October, wall: 100);
        var database = await api.CreateDatabaseAsync();
        await using var app = Start(database);
        using var client = ClientFor(app, Guid.NewGuid());

        using var other = await PostPrices(client, "texto"u8.ToArray());
        foreach (var month in new[] { "09/2026", "10/2026", "11/2026", "11/2026" })
        {
            await SendPrices(client, Sinapi.Workbook(month));
        }

        using var fourth = await PostPrices(client, Sinapi.Workbook("12/2026"));
        await ExecuteAsync(database, """UPDATE costs.references SET "ExpiresAt" = now()""");
        var left = await References(client);
        using var renewed = await PostPrices(client, Sinapi.Workbook("12/2026"));

        Assert.Equal("not-sinapi", await Code(other));
        Assert.Equal((HttpStatusCode.TooManyRequests, "reference-limit"), (fourth.StatusCode, await Code(fourth)));
        Assert.Equal([October], left.Select(reference => reference.Id));
        Assert.Equal(HttpStatusCode.OK, renewed.StatusCode);
        Assert.Equal(1, await ScalarAsync<long>(database, "SELECT count(*) FROM costs.references"));
    }

    [Fact]
    public async Task Compositions_are_searched_by_text_and_unit()
    {
        Publish(October, wall: 100);
        await using var app = Start(await api.CreateDatabaseAsync());
        using var client = ClientFor(app, Guid.NewGuid());

        var path = $"/api/cost-references/{October}/compositions";
        var found = await client.GetFromJsonAsync<List<Composition>>($"{path}?search=parede&unit=m²&unit=m", Cancellation);
        using var unknown = await client.GetAsync("/api/cost-references/outra/compositions", Cancellation);

        Assert.Equal(["PAREDE"], found!.Select(composition => composition.Code));
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    private WebApplicationFactory<Program> Start(string database) =>
        api.Start(database, ("Costs:References", _references.FullName));

    private void Publish(string id, decimal wall) => File.WriteAllText(
        Path.Combine(_references.FullName, $"{id}.json"),
        JsonSerializer.Serialize(
            new ReferenceFile(
                new(id, "Teste", "SP", id[^7..], "", "", "", true),
                [new("PAREDE", "Parede pronta", "m²", wall), new("CONCRETO", "Parede de concreto", "m³", 1)]),
            JsonSerializerOptions.Web));

    private static async Task<string> Import(HttpClient client)
    {
        var import = await Send(client, Ifcs.Sample);
        await Finished(client, import.Id);
        return $"/api/imports/{import.Id}/budget";
    }

    private static async Task Put(HttpClient client, string path, BudgetChoice choice)
    {
        using var response = await client.PutAsJsonAsync($"{path}/items", choice, Cancellation);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<List<CostReference>> References(HttpClient client) =>
        (await client.GetFromJsonAsync<List<CostReference>>("/api/cost-references", Cancellation))!;

    private static async Task<HttpResponseMessage> PostPrices(HttpClient client, byte[] file)
    {
        using var form = new MultipartFormDataContent
        {
            { new ByteArrayContent(file), "file", "SINAPI.zip" },
            { new StringContent("SP"), "state" },
            { new StringContent(nameof(SinapiBasis.WithoutRelief)), "basis" },
        };
        return await client.PostAsync("/api/cost-references", form, Cancellation);
    }

    private static async Task<CostReference> SendPrices(HttpClient client, byte[] file)
    {
        using var response = await PostPrices(client, file);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CostReference>(Cancellation))!;
    }

    private static async Task<string> Code(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>(Cancellation))!.Extensions["code"]!.ToString()!;
}

using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Volumetra.Budgets;
using Volumetra.Costs;
using Volumetra.Takeoff;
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
        ImportedWall wall;
        await using (var app = Start(database))
        {
            using var client = ClientFor(app, visitor);
            wall = await Import(client);
            var empty = await client.GetFromJsonAsync<Budget>(wall.Path, Cancellation);
            Assert.Equal((0, 0m, 12), (empty!.Items.Count, empty.Total, empty.Elements));

            await Put(client, wall.Path, wall.With("PAREDE", "NetSideArea", 1));
            await Put(client, wall.Path, wall.With("PAREDE", "NetSideArea", 2));
        }

        await using var restarted = Start(database);
        using var again = ClientFor(restarted, visitor);
        var item = Assert.Single((await again.GetFromJsonAsync<Budget>(wall.Path, Cancellation))!.Items);
        Assert.Equal((2m, 12.69m, 1269m), (item.Factor, item.Quantity, item.Total));

        using var removed = await again.DeleteAsync(
            $"{wall.Path}/items?model={wall.Model}&line={wall.Line}&composition=PAREDE", Cancellation);
        Assert.Empty((await removed.Content.ReadFromJsonAsync<Budget>(Cancellation))!.Items);
    }

    [Fact]
    public async Task Newer_prices_do_not_change_a_budget_until_the_person_asks()
    {
        var database = await api.CreateDatabaseAsync();
        var visitor = Guid.NewGuid();
        Publish(October, wall: 100);
        ImportedWall wall;
        await using (var app = Start(database))
        {
            using var client = ClientFor(app, visitor);
            wall = await Import(client);
            await Put(client, wall.Path, wall.With("PAREDE", "NetSideArea", 1));
        }

        Publish(November, wall: 200);
        await using var updated = Start(database);
        using var again = ClientFor(updated, visitor);
        var references = await again.GetFromJsonAsync<List<CostReference>>("/api/cost-references", Cancellation);
        var before = await again.GetFromJsonAsync<Budget>(wall.Path, Cancellation);
        using var response = await again.PutAsJsonAsync($"{wall.Path}/reference", new ReferenceChoice(November), Cancellation);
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
        var wall = await Import(client);

        await Refused("unknown-composition", wall.With("OUTRA", "NetSideArea", 1));
        await Refused("unknown-line", wall.With("PAREDE", "NetSideArea", 1) with { Line = "outra" });
        await Refused("wrong-measure", wall.With("PAREDE", "NetVolume", 1));
        await Refused("wrong-factor", wall.With("PAREDE", "NetSideArea", 0));
        using var reference = await client.PutAsJsonAsync($"{wall.Path}/reference", new ReferenceChoice("outra"), Cancellation);
        Assert.Equal("unknown-reference", await Code(reference));

        async Task Refused(string code, BudgetChoice choice)
        {
            using var response = await client.PutAsJsonAsync($"{wall.Path}/items", choice, Cancellation);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            Assert.Equal(code, await Code(response));
        }
    }

    [Fact]
    public async Task Budget_belongs_to_whoever_created_the_project_and_goes_away_with_it()
    {
        Publish(October, wall: 100);
        var database = await api.CreateDatabaseAsync();
        await using var app = Start(database);
        using var owner = ClientFor(app, Guid.NewGuid());
        using var other = ClientFor(app, Guid.NewGuid());
        var wall = await Import(owner);
        await Put(owner, wall.Path, wall.With("PAREDE", "NetSideArea", 1));

        using var read = await other.GetAsync(wall.Path, Cancellation);
        using var written = await other.PutAsJsonAsync(
            $"{wall.Path}/items", wall.With("PAREDE", "NetSideArea", 5), Cancellation);
        using var deleted = await owner.DeleteAsync(wall.Path[..^"/budget".Length], Cancellation);

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (read.StatusCode, written.StatusCode));
        Assert.Equal(0, await ScalarAsync<long>(database, "SELECT count(*) FROM budgets.items"));
    }

    [Fact]
    public async Task Project_has_its_own_budget_and_warns_when_a_model_leaves()
    {
        Publish(October, wall: 100);
        var database = await api.CreateDatabaseAsync();
        await using var app = Start(database);
        using var client = ClientFor(app, Guid.NewGuid());
        using var other = ClientFor(app, Guid.NewGuid());
        var wall = await Import(client);
        var second = await Import(client, Ifcs.Structure, Ifcs.InnerWallId);
        var id = Guid.NewGuid();
        var project = $"/api/projects/{id}";
        await SaveProject(client, id, wall.Model, second.Model);

        await Put(client, $"{project}/budget", wall.With("PAREDE", "NetSideArea", 1));
        await Put(client, $"{project}/budget", second.With("PAREDE", "NetSideArea", 1));
        var both = await client.GetFromJsonAsync<Budget>($"{project}/budget", Cancellation);
        var alone = await client.GetFromJsonAsync<Budget>(wall.Path, Cancellation);
        await SaveProject(client, id, wall.Model);
        var left = await client.GetFromJsonAsync<Budget>($"{project}/budget", Cancellation);
        using var hidden = await other.GetAsync($"{project}/budget", Cancellation);

        Assert.Equal(635m + 1522m, both!.Total);
        Assert.Empty(alone!.Items);
        Assert.Equal([null, CostIssue.LineGone], left!.Items.Select(item => item.Issue));
        Assert.Equal(635m, left.Total);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);

        await ExecuteAsync(database, "DELETE FROM models.projects");
        Assert.Equal(0, await ScalarAsync<long>(database, "SELECT count(*) FROM budgets.items"));
    }

    [Fact]
    public async Task Uploaded_prices_are_seen_only_by_whoever_sent_them()
    {
        Publish(October, wall: 100);
        await using var app = Start(await api.CreateDatabaseAsync());
        using var owner = ClientFor(app, Guid.NewGuid());
        using var other = ClientFor(app, Guid.NewGuid());
        var wall = await Import(owner);

        var first = await SendPrices(owner, Sinapi.Workbook(firstCost: "100"));
        var again = await SendPrices(owner, Sinapi.Monthly(Sinapi.Workbook(firstCost: "200")));
        await Put(owner, wall.Path, wall.With("101", "NetSideArea", 1));
        var budget = await owner.GetFromJsonAsync<Budget>(wall.Path, Cancellation);
        using var hidden = await other.GetAsync($"/api/cost-references/{first.Id}/compositions", Cancellation);

        Assert.Equal(first, again);
        Assert.Equal((first.Id, 1270m), (budget!.Reference.Id, budget.Total));
        Assert.Equal([first.Id, October], (await References(owner)).Select(reference => reference.Id));
        Assert.Equal([October], (await References(other)).Select(reference => reference.Id));
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
    }

    [Fact]
    public async Task Prices_in_use_stay_with_the_budget_and_their_absence_is_explained()
    {
        Publish(October, wall: 100);
        var database = await api.CreateDatabaseAsync();
        await using var app = Start(database);
        using var client = ClientFor(app, Guid.NewGuid());
        var wall = await Import(client);
        await SendPrices(client, Sinapi.Workbook());
        await Put(client, wall.Path, wall.With("101", "NetSideArea", 1));

        Assert.Equal(1, await ScalarAsync<long>(
            database, """SELECT count(*) FROM costs.references WHERE "ExpiresAt" > now() + interval '89 days'"""));

        await ExecuteAsync(database, "DELETE FROM costs.references");
        using var gone = await client.GetAsync(wall.Path, Cancellation);
        using var replaced = await client.PutAsJsonAsync($"{wall.Path}/reference", new ReferenceChoice(October), Cancellation);
        var budget = await replaced.Content.ReadFromJsonAsync<Budget>(Cancellation);

        Assert.Equal((HttpStatusCode.Conflict, "prices-gone"), (gone.StatusCode, await Code(gone)));
        Assert.Equal((October, CostIssue.NotInReference), (budget!.Reference.Id, Assert.Single(budget.Items).Issue));
    }

    [Fact]
    public async Task Upload_of_prices_is_limited_and_refuses_other_files()
    {
        Publish(October, wall: 100);
        var database = await api.CreateDatabaseAsync();
        await using var app = Start(database);
        using var client = ClientFor(app, Guid.NewGuid());

        using var other = await PostPrices(client, "texto"u8.ToArray());
        foreach (var month in new[] { "06/2026", "07/2026", "08/2026", "09/2026", "10/2026", "11/2026", "11/2026" })
        {
            await SendPrices(client, Sinapi.Workbook(month));
        }

        using var seventh = await PostPrices(client, Sinapi.Workbook("12/2026"));
        await ExecuteAsync(database, """UPDATE costs.references SET "ExpiresAt" = now()""");
        var left = await References(client);
        using var renewed = await PostPrices(client, Sinapi.Workbook("12/2026"));

        Assert.Equal("not-sinapi", await Code(other));
        Assert.Equal((HttpStatusCode.TooManyRequests, "reference-limit"), (seventh.StatusCode, await Code(seventh)));
        Assert.Equal([October], left.Select(reference => reference.Id));
        Assert.Equal(HttpStatusCode.OK, renewed.StatusCode);
        Assert.Equal(1, await ScalarAsync<long>(database, "SELECT count(*) FROM costs.references"));
    }

    [Fact]
    public async Task Expired_prices_are_deleted_even_when_nobody_sends_others()
    {
        Publish(October, wall: 100);
        var database = await api.CreateDatabaseAsync();
        await using (var app = Start(database))
        {
            using var client = ClientFor(app, Guid.NewGuid());
            await SendPrices(client, Sinapi.Workbook());
        }

        await ExecuteAsync(database, """UPDATE costs.references SET "ExpiresAt" = now()""");
        await using var restarted = Start(database);
        using var _ = restarted.CreateClient();

        await Eventually(async () => await ScalarAsync<long>(database, "SELECT count(*) FROM costs.references") == 0);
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

    [Fact]
    public async Task Suggestions_enter_the_budget_until_confirmed_or_dismissed()
    {
        PublishSinapi();
        await using var app = Start(await api.CreateDatabaseAsync());
        using var client = ClientFor(app, Guid.NewGuid());
        var wall = await Import(client, Ifcs.With(PlasteredWall), "2O2Fr$t4X7Zf8NOew3FL01");

        var suggested = await client.GetFromJsonAsync<Budget>(wall.Path, Cancellation);
        using var removal = await client.DeleteAsync(
            $"{wall.Path}/items?model={wall.Model}&line={wall.Line}&composition=87879", Cancellation);
        var afterRemoval = await removal.Content.ReadFromJsonAsync<Budget>(Cancellation);
        using var confirmation = await client.PostAsync($"{wall.Path}/suggestions/confirmation", null, Cancellation);
        var confirmed = await confirmation.Content.ReadFromJsonAsync<Budget>(Cancellation);

        Assert.Equal(["103368", "87879", "104958"], suggested!.Items.Select(item => item.Code));
        Assert.Equal(["Tijolo furado", "Reboco", "Reboco"], suggested.Items.Select(item => item.SuggestedFrom));
        Assert.Equal(1000 + 100 + 400, suggested.Total);
        Assert.Equal(["103368", "104958"], afterRemoval!.Items.Select(item => item.Code));
        Assert.Equal(afterRemoval.Items.Select(item => (item.Code, item.Total)), confirmed!.Items.Select(item => (item.Code, item.Total)));
        Assert.All(confirmed.Items, item => Assert.Null(item.SuggestedFrom));
        Assert.Equal(1400, (await client.GetFromJsonAsync<Budget>(wall.Path, Cancellation))!.Total);
    }

    private const string PlasteredWall = """
        #1=IFCSIUNIT(*,.LENGTHUNIT.,$,.METRE.);
        #2=IFCSIUNIT(*,.AREAUNIT.,$,.SQUARE_METRE.);
        #3=IFCUNITASSIGNMENT((#1,#2));
        #4=IFCPROJECT('2O2Fr$t4X7Zf8NOew3FL00',$,'P',$,$,$,$,$,#3);
        #5=IFCWALL('2O2Fr$t4X7Zf8NOew3FL01',$,'W',$,$,$,$,$,$);
        #6=IFCQUANTITYAREA('NetSideArea',$,$,10.,$);
        #7=IFCELEMENTQUANTITY('2O2Fr$t4X7Zf8NOew3FL02',$,'Qto_WallBaseQuantities',$,$,(#6));
        #8=IFCRELDEFINESBYPROPERTIES('2O2Fr$t4X7Zf8NOew3FL03',$,$,$,(#5),#7);
        #9=IFCMATERIAL('Tijolo furado',$,$);
        #10=IFCMATERIAL('Reboco',$,$);
        #11=IFCMATERIALLAYER(#10,0.02,$,$,$,$,$);
        #12=IFCMATERIALLAYER(#9,0.14,$,$,$,$,$);
        #13=IFCMATERIALLAYERSET((#11,#12,#11),$,$);
        #14=IFCRELASSOCIATESMATERIAL('2O2Fr$t4X7Zf8NOew3FL04',$,$,$,(#5),#13);
        """;

    private void PublishSinapi() => File.WriteAllText(
        Path.Combine(_references.FullName, "teste-sinapi.json"),
        JsonSerializer.Serialize(
            new ReferenceFile(
                new("teste-sinapi", "SINAPI", "SP", "2026-11", "", "", "", false),
                [
                    new("103368", "Alvenaria", "m²", 100),
                    new("87879", "Chapisco", "m²", 5),
                    new("104958", "Massa única", "m²", 20),
                ]),
            JsonSerializerOptions.Web));

    private WebApplicationFactory<Program> Start(string database) =>
        api.Start(database, ("Costs:References", _references.FullName));

    private void Publish(string id, decimal wall) => File.WriteAllText(
        Path.Combine(_references.FullName, $"{id}.json"),
        JsonSerializer.Serialize(
            new ReferenceFile(
                new(id, "Teste", "SP", id[^7..], "", "", "", true),
                [new("PAREDE", "Parede pronta", "m²", wall), new("CONCRETO", "Parede de concreto", "m³", 1)]),
            JsonSerializerOptions.Web));

    private static Task<ImportedWall> Import(HttpClient client) => Import(client, Ifcs.Sample, Ifcs.WallId);

    private static async Task<ImportedWall> Import(HttpClient client, byte[] ifc, string wall)
    {
        var import = await Send(client, ifc);
        await Finished(client, import.Id);
        var project = await SaveProject(client, Guid.NewGuid(), import.Id);
        var takeoff = await client.GetFromJsonAsync<ProjectTakeoff>($"/api/projects/{project.Id}/takeoff", Cancellation);
        return new($"/api/projects/{project.Id}/budget", import.Id, Assert.Single(takeoff!.Models).Takeoff.Lines.Single(line => line.ElementIds.Contains(wall)).Id);
    }

    private sealed record ImportedWall(string Path, Guid Model, string Line)
    {
        public BudgetChoice With(string composition, string measure, decimal factor) =>
            new(Model.ToString(), Line, composition, measure, factor);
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

using System.Net;
using Volumetra.Models.Importing;
using Volumetra.Models.Projects;
using Volumetra.Takeoff;
using Xunit;
using static Volumetra.Api.Tests.ApiFixture;

namespace Volumetra.Api.Tests;

public sealed class ProjectsTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Architecture_and_structure_are_measured_together_without_double_counting()
    {
        await using var app = api.Start(await api.CreateDatabaseAsync());
        using var client = ClientFor(app, Guid.NewGuid());
        var architecture = await Import(client, Ifcs.Sample, "arquitetura.ifc");
        var structure = await Import(client, Ifcs.Structure, "estrutura.ifc");

        var project = await Saved(client, Guid.NewGuid(), new("Casa", [architecture, structure], false));
        var takeoff = await client.GetFromJsonAsync<ProjectTakeoff>($"/api/projects/{project.Id}/takeoff", Cancellation);

        Assert.Equal(["arquitetura.ifc", "estrutura.ifc"], takeoff!.Models.Select(model => model.Name));
        Assert.Contains(takeoff.Repetitions, repetition => repetition.GlobalId == Ifcs.ChimneyId);
        var counted = takeoff.Models.SelectMany(model => model.Takeoff.Lines).SelectMany(line => line.ElementIds).ToList();
        Assert.Equal(counted.Distinct().Count(), counted.Count);
        Assert.Contains(Ifcs.ChimneyId, counted);
    }

    [Fact]
    public async Task Saving_again_replaces_the_project_instead_of_creating_another()
    {
        await using var app = api.Start(await api.CreateDatabaseAsync());
        using var client = ClientFor(app, Guid.NewGuid());
        var model = await Import(client, Ifcs.Sample, "arquitetura.ifc");
        var id = Guid.NewGuid();

        await Saved(client, id, new("Casa", [model], false));
        await Saved(client, id, new("Casa da praia", [model], true));

        var project = Assert.Single((await client.GetFromJsonAsync<List<ProjectView>>("/api/projects", Cancellation))!);
        Assert.Equal((id, "Casa da praia", true), (project.Id, project.Name, project.CountRepetitions));
    }

    [Fact]
    public async Task Project_and_its_models_belong_to_whoever_sent_them()
    {
        await using var app = api.Start(await api.CreateDatabaseAsync());
        using var owner = ClientFor(app, Guid.NewGuid());
        using var other = ClientFor(app, Guid.NewGuid());
        var model = await Import(owner, Ifcs.Sample, "arquitetura.ifc");
        var foreign = await Import(other, Ifcs.Sample, "arquitetura.ifc");
        var project = await Saved(owner, Guid.NewGuid(), new("Casa", [model], false));

        Assert.Equal(HttpStatusCode.NotFound, await Status(other.GetAsync($"/api/projects/{project.Id}", Cancellation)));
        Assert.Equal(HttpStatusCode.NotFound, await Status(other.GetAsync($"/api/projects/{project.Id}/takeoff", Cancellation)));
        Assert.Equal(HttpStatusCode.NotFound, await Status(Put(other, project.Id, new("Minha", [foreign], false))));
        Assert.Equal(HttpStatusCode.NotFound, await Status(Put(other, Guid.NewGuid(), new("Minha", [model], false))));
    }

    [Fact]
    public async Task Invalid_definition_is_refused()
    {
        await using var app = api.Start(await api.CreateDatabaseAsync());
        using var client = ClientFor(app, Guid.NewGuid());
        var model = Guid.NewGuid();

        foreach (var definition in new ProjectDefinition[]
        {
            new(" ", [model], false),
            new(new string('a', 101), [model], false),
            new("Casa", null!, false),
            new("Casa", [model, model], false),
            new("Casa", [.. Enumerable.Range(0, 11).Select(_ => Guid.NewGuid())], false),
        })
        {
            Assert.Equal(HttpStatusCode.BadRequest, await Status(Put(client, Guid.NewGuid(), definition)));
        }
    }

    [Fact]
    public async Task Visitor_cannot_create_projects_without_end_but_can_still_change_them()
    {
        await using var app = api.Start(await api.CreateDatabaseAsync(), ("Projects:PerVisitor", "1"));
        using var client = ClientFor(app, Guid.NewGuid());
        var model = await Import(client, Ifcs.Sample, "arquitetura.ifc");
        var first = await Saved(client, Guid.NewGuid(), new("Casa", [model], false));

        Assert.Equal(HttpStatusCode.TooManyRequests, await Status(Put(client, Guid.NewGuid(), new("Outra", [model], false))));
        Assert.Equal("Reforma", (await Saved(client, first.Id, new("Reforma", [model], false))).Name);
    }

    [Fact]
    public async Task Project_that_lost_a_model_is_not_shown_smaller_than_it_was()
    {
        var database = await api.CreateDatabaseAsync();
        await using var app = api.Start(database);
        using var client = ClientFor(app, Guid.NewGuid());
        var architecture = await Import(client, Ifcs.Sample, "arquitetura.ifc");
        var structure = await Import(client, Ifcs.Structure, "estrutura.ifc");
        var project = await Saved(client, Guid.NewGuid(), new("Casa", [architecture, structure], false));

        await ExecuteAsync(database, $"""DELETE FROM models.imports WHERE "Id" = '{structure}'""");

        Assert.Equal(HttpStatusCode.NotFound, await Status(client.GetAsync($"/api/projects/{project.Id}", Cancellation)));
        Assert.Equal(HttpStatusCode.NotFound, await Status(client.GetAsync($"/api/projects/{project.Id}/takeoff", Cancellation)));
        Assert.Empty((await client.GetFromJsonAsync<List<ProjectView>>("/api/projects", Cancellation))!);
    }

    [Fact]
    public async Task Project_starts_empty_and_receives_models_later()
    {
        await using var app = api.Start(await api.CreateDatabaseAsync());
        using var client = ClientFor(app, Guid.NewGuid());
        var project = await Saved(client, Guid.NewGuid(), new("Casa", [], false));

        var listed = Assert.Single((await client.GetFromJsonAsync<List<ProjectView>>("/api/projects", Cancellation))!);
        var model = await Import(client, Ifcs.Sample, "arquitetura.ifc");
        var filled = await Saved(client, project.Id, new("Casa", [model], false));

        Assert.Empty(listed.Models);
        Assert.Equal([model], filled.Models.Select(view => view.Id));
    }

    [Fact]
    public async Task Project_outlives_the_upload_window_and_opening_it_renews_the_deadline()
    {
        var database = await api.CreateDatabaseAsync();
        await using var app = api.Start(database, ("Imports:Retention", "00:00:20"), ("Projects:Retention", "90.00:00:00"));
        using var client = ClientFor(app, Guid.NewGuid());
        var model = await Import(client, Ifcs.Sample, "arquitetura.ifc");
        var project = await Saved(client, Guid.NewGuid(), new("Casa", [model], false));
        await ExecuteAsync(database, """
            UPDATE models.projects SET "ExpiresAt" = now() + interval '1 day';
            UPDATE models.imports SET "ExpiresAt" = now() + interval '1 day';
            """);

        var opened = await client.GetFromJsonAsync<ProjectView>($"/api/projects/{project.Id}", Cancellation);

        Assert.True(project.ExpiresAt > DateTimeOffset.UtcNow.AddDays(89));
        Assert.True(opened!.ExpiresAt > DateTimeOffset.UtcNow.AddDays(89));
        Assert.Equal(1, await ScalarAsync<long>(database, """
            SELECT count(*) FROM models.projects p JOIN models.imports i ON i."Id" = ANY (p."ModelIds")
            WHERE p."ExpiresAt" = i."ExpiresAt" AND p."ExpiresAt" > now() + interval '89 days'
            """));
    }

    [Fact]
    public async Task Model_is_deleted_with_the_last_project_that_uses_it()
    {
        var database = await api.CreateDatabaseAsync();
        await using var app = api.Start(database);
        using var client = ClientFor(app, Guid.NewGuid());
        using var other = ClientFor(app, Guid.NewGuid());
        var model = await Import(client, Ifcs.Sample, "arquitetura.ifc");
        var first = await Saved(client, Guid.NewGuid(), new("Casa", [model], false));
        var second = await Saved(client, Guid.NewGuid(), new("Reforma", [model], false));

        Assert.Equal(HttpStatusCode.NoContent, await Status(other.DeleteAsync($"/api/projects/{first.Id}", Cancellation)));
        Assert.Equal(2, await ScalarAsync<long>(database, "SELECT count(*) FROM models.projects"));

        await client.DeleteAsync($"/api/projects/{first.Id}", Cancellation);
        Assert.Equal(1, await ScalarAsync<long>(database, "SELECT count(*) FROM models.import_results"));

        await client.DeleteAsync($"/api/projects/{second.Id}", Cancellation);
        Assert.Equal(0, await ScalarAsync<long>(database, "SELECT count(*) FROM models.import_results"));
        Assert.Equal(HttpStatusCode.NotFound, await Status(client.GetAsync($"/api/projects/{second.Id}", Cancellation)));
    }

    private static Task<HttpResponseMessage> Put(HttpClient client, Guid id, ProjectDefinition definition) =>
        client.PutAsJsonAsync($"/api/projects/{id}", definition, Cancellation);

    private static async Task<ProjectView> Saved(HttpClient client, Guid id, ProjectDefinition definition)
    {
        using var response = await Put(client, id, definition);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProjectView>(Cancellation))!;
    }

    private static async Task<HttpStatusCode> Status(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        return response.StatusCode;
    }

    private static async Task<Guid> Import(HttpClient client, byte[] ifc, string name)
    {
        using var response = await client.PostAsync("/api/imports", Form(Ifcs.Gzip(ifc), name), Cancellation);
        response.EnsureSuccessStatusCode();
        var id = (await response.Content.ReadFromJsonAsync<ImportView>(Cancellation))!.Id;
        await client.GetStringAsync($"/api/imports/{id}/events", Cancellation);
        return id;
    }
}

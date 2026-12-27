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
            new("Casa", [], false),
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
    public async Task Project_ends_with_the_first_of_its_models_instead_of_shrinking()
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

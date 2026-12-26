using System.Net;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Volumetra.Models.Importing;
using Volumetra.Takeoff;
using Xunit;
using static Volumetra.Api.Tests.ApiFixture;

namespace Volumetra.Api.Tests;

public sealed class ImportsTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Uploaded_file_is_read_and_then_deleted()
    {
        var database = await api.CreateDatabaseAsync();
        await using var app = api.Start(database);
        using var client = ClientFor(app, Guid.NewGuid());

        var created = await Send(client, Ifcs.Sample);
        var finished = await Finished(client, created.Id);

        Assert.Equal(ImportStatus.Completed, finished.Status);
        Assert.Equal("casa.ifc", finished.FileName);
        Assert.Equal((13, 0), (finished.Elements, finished.Problems));
        var takeoff = await client.GetFromJsonAsync<ModelTakeoff>($"/api/imports/{created.Id}/takeoff", Cancellation);
        Assert.Equal(13, takeoff!.Elements.Count);
        var line = takeoff.Lines.Single(line => line.ElementIds.Contains(Ifcs.WallId));
        Assert.Equal(["Length", "NetSideArea", "NetVolume"], line.Totals.Select(total => total.Name));
        Assert.Equal(0, await ScalarAsync<long>(database, "SELECT count(*) FROM models.import_files"));
    }

    [Fact]
    public async Task Sending_the_same_file_again_returns_the_same_import()
    {
        await using var app = api.Start(await api.CreateDatabaseAsync());
        using var client = ClientFor(app, Guid.NewGuid());

        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Send(client, Ifcs.Sample)));

        Assert.Single(answers.Select(answer => answer.Id).Distinct());
        var list = await List(client);
        Assert.Single(list.Imports);
        Assert.Equal(2, list.Remaining);
    }

    [Fact]
    public async Task Result_of_an_older_version_is_replaced_when_the_file_is_sent_again()
    {
        var database = await api.CreateDatabaseAsync();
        await using var app = api.Start(database);
        using var client = ClientFor(app, Guid.NewGuid());
        var old = await Send(client, Ifcs.Sample);
        await Finished(client, old.Id);
        await ExecuteAsync(database, """UPDATE models.imports SET "Reader" = 0; UPDATE models.import_results SET "ElementsJson" = '[{}]'""");

        using var refused = await client.GetAsync($"/api/imports/{old.Id}/takeoff", Cancellation);
        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        Assert.True(Assert.Single((await List(client)).Imports).Outdated);

        var renewed = await Send(client, Ifcs.Sample);
        Assert.False((await Finished(client, renewed.Id)).Outdated);
        Assert.NotNull(await client.GetFromJsonAsync<ModelTakeoff>($"/api/imports/{renewed.Id}/takeoff", Cancellation));
        Assert.Equal(2, (await List(client)).Remaining);
    }

    [Fact]
    public async Task Import_belongs_to_whoever_sent_it()
    {
        await using var app = api.Start(await api.CreateDatabaseAsync());
        using var owner = ClientFor(app, Guid.NewGuid());
        using var other = ClientFor(app, Guid.NewGuid());
        var import = await Send(owner, Ifcs.Sample);
        await Finished(owner, import.Id);

        foreach (var path in new[] { "", "/events", "/takeoff" })
        {
            using var response = await other.GetAsync($"/api/imports/{import.Id}{path}", Cancellation);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        Assert.Empty((await List(other)).Imports);
    }

    [Fact]
    public async Task Limits_hold_even_for_simultaneous_uploads()
    {
        await using var app = api.Start(await api.CreateDatabaseAsync(), ("Imports:PerDay", "5"));
        using var first = ClientFor(app, Guid.NewGuid());
        using var second = ClientFor(app, Guid.NewGuid());

        var ofFirst = await Task.WhenAll(Enumerable.Range(0, 5).Select(i => Post(first, Numbered(i))));
        var ofSecond = await Task.WhenAll(Enumerable.Range(0, 3).Select(i => Post(second, Numbered(i))));

        Assert.Equal(3, ofFirst.Count(response => response.StatusCode == HttpStatusCode.Accepted));
        Assert.Equal(["visitor-limit"], await Codes(ofFirst));
        Assert.Equal(2, ofSecond.Count(response => response.StatusCode == HttpStatusCode.Accepted));
        Assert.Equal(["daily-limit"], await Codes(ofSecond));
    }

    [Fact]
    public async Task Invalid_content_is_refused_without_using_an_upload()
    {
        await using var app = api.Start(
            await api.CreateDatabaseAsync(), ("Imports:MaxFileBytes", "200000"), ("Imports:MaxCompressedBytes", "50000"));
        using var client = ClientFor(app, Guid.NewGuid());

        await Refused(HttpStatusCode.UnprocessableEntity, "not-ifc", Ifcs.Gzip("texto qualquer"u8.ToArray()));
        await Refused(HttpStatusCode.UnprocessableEntity, "truncated", Ifcs.Gzip(Ifcs.Sample[..^100]));
        await Refused(HttpStatusCode.UnprocessableEntity, "malformed", Ifcs.Gzip(Ifcs.With("#1=IFCWALL(;")));
        await Refused(HttpStatusCode.BadRequest, "not-gzip", Ifcs.With(""));
        // Poucos KB que descompactados passariam do limite.
        await Refused(HttpStatusCode.RequestEntityTooLarge, "too-large", Ifcs.Gzip([.. Ifcs.With(""), .. new byte[5_000_000]]));
        await Refused(HttpStatusCode.RequestEntityTooLarge, "too-large", new byte[60_000]);
        Assert.Equal(3, (await List(client)).Remaining);

        async Task Refused(HttpStatusCode status, string code, byte[] body)
        {
            using var response = await client.PostAsync("/api/imports", Form(body), Cancellation);
            Assert.Equal(status, response.StatusCode);
            Assert.Equal([code], await Codes([response]));
        }
    }

    [Fact]
    public async Task Import_left_by_a_crashed_instance_is_resumed_when_its_lease_ends()
    {
        var database = await api.CreateDatabaseAsync();
        var visitor = Guid.NewGuid();
        var id = await Interrupted(database, visitor, attempts: 1, leaseSeconds: 3);

        await using var app = api.Start(database);
        using var client = ClientFor(app, visitor);
        var before = await client.GetFromJsonAsync<ImportView>($"/api/imports/{id}", Cancellation);
        var finished = await Finished(client, id);

        Assert.Equal(ImportStatus.Processing, before!.Status);
        Assert.Equal(ImportStatus.Completed, finished.Status);
        Assert.Equal(2, await ScalarAsync<int>(database, """SELECT "Attempt" FROM models.imports"""));
    }

    [Fact]
    public async Task File_that_always_brings_the_api_down_stops_being_tried()
    {
        var database = await api.CreateDatabaseAsync();
        var visitor = Guid.NewGuid();
        var id = await Interrupted(database, visitor, attempts: 3, leaseSeconds: -1);

        await using var app = api.Start(database);
        using var client = ClientFor(app, visitor);
        var finished = await Finished(client, id);

        Assert.Equal((ImportStatus.Failed, ImportFailure.Interrupted), (finished.Status, finished.Failure));
        Assert.Equal(0, await ScalarAsync<long>(database, "SELECT count(*) FROM models.import_files"));
    }

    [Fact]
    public async Task Two_instances_finish_every_import_once()
    {
        var database = await api.CreateDatabaseAsync();
        await using var first = api.Start(database, ("Imports:PerVisitor", "10"));
        await using var second = api.Start(database, ("Imports:PerVisitor", "10"));
        var visitor = Guid.NewGuid();
        using var firstClient = ClientFor(first, visitor);
        using var secondClient = ClientFor(second, visitor);

        var sent = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Send(i % 2 == 0 ? firstClient : secondClient, Numbered(i))));

        await Eventually(async () => (await List(firstClient)).Imports.All(import => import.Status == ImportStatus.Completed));
        Assert.Equal(8, sent.Length);
        Assert.Equal(8, await ScalarAsync<long>(database, """SELECT count(*) FROM models.imports WHERE "Attempt" = 1"""));
    }

    [Fact]
    public async Task Expired_import_disappears_and_gives_the_upload_back()
    {
        var database = await api.CreateDatabaseAsync();
        await using var app = api.Start(database, ("Imports:Retention", "00:00:02"));
        using var client = ClientFor(app, Guid.NewGuid());
        var import = await Send(client, Ifcs.Sample);

        // Sem nenhum pedido novo: a própria API acorda na hora de apagar.
        await Eventually(async () => await ScalarAsync<long>(database, "SELECT count(*) FROM models.imports") == 0);

        using var response = await client.GetAsync($"/api/imports/{import.Id}", Cancellation);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(3, (await List(client)).Remaining);
    }

    private static byte[] Numbered(int number) =>
        Ifcs.With($"#1=IFCWALL('1AQAupaRP1txwK1AGiN61V',$,'Parede {number}',$,$,$,$,$,$);");

    private static Task<HttpResponseMessage> Post(HttpClient client, byte[] ifc) =>
        client.PostAsync("/api/imports", Form(Ifcs.Gzip(ifc)), Cancellation);

    private static async Task<ImportView> Send(HttpClient client, byte[] ifc)
    {
        using var response = await Post(client, ifc);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ImportView>(Cancellation))!;
    }

    private static async Task<ImportList> List(HttpClient client) =>
        (await client.GetFromJsonAsync<ImportList>("/api/imports", Cancellation))!;

    private static async Task<string[]> Codes(IEnumerable<HttpResponseMessage> responses)
    {
        var problems = await Task.WhenAll(responses
            .Where(response => !response.IsSuccessStatusCode)
            .Select(response => response.Content.ReadFromJsonAsync<ProblemDetails>(Cancellation)));
        return [.. problems.Select(problem => problem!.Extensions["code"]!.ToString()!).Distinct()];
    }

    private static async Task<ImportView> Finished(HttpClient client, Guid id)
    {
        await using var stream = await client.GetStreamAsync($"/api/imports/{id}/events", Cancellation);
        var events = SseParser.Create(stream, (_, data) => JsonSerializer.Deserialize<ImportView>(data, JsonSerializerOptions.Web)!);
        ImportView? last = null;
        await foreach (var item in events.EnumerateAsync(Cancellation))
        {
            last = item.Data;
        }

        Assert.NotNull(last);
        return last;
    }

    /// <summary>Deixa no banco o que restaria se a API caísse no meio do processamento.</summary>
    private async Task<Guid> Interrupted(string database, Guid visitor, int attempts, int leaseSeconds)
    {
        Guid id;
        await using (var app = api.Start(database))
        {
            using var client = ClientFor(app, visitor);
            id = (await Send(client, Ifcs.Sample)).Id;
            await Finished(client, id);
        }

        var gzip = Convert.ToHexString(Ifcs.Gzip(Ifcs.Sample));
        await ExecuteAsync(database, $"""
            DELETE FROM models.import_results;
            INSERT INTO models.import_files VALUES ('{id}', '\x{gzip}');
            UPDATE models.imports SET "Status" = 'Processing', "Elements" = NULL,
                "Attempt" = {attempts}, "LeaseUntil" = now() + interval '{leaseSeconds} seconds';
            """);
        return id;
    }

    private static async Task Eventually(Func<Task<bool>> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (!await condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "A condição não foi atingida em 30 segundos.");
            await Task.Delay(100, Cancellation);
        }
    }
}

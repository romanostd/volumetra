using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Volumetra.Costs;
using Xunit;
using static Volumetra.Api.Tests.ApiFixture;

namespace Volumetra.Api.Tests;

public sealed class SinapiUpdaterTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly DateTimeOffset Today = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Newest_month_available_is_offered_to_every_visitor()
    {
        var caixa = new Caixa(("2026-10", File("10/2026")), ("2026-09", File("09/2026")));
        await using var app = Start(await api.CreateDatabaseAsync(), caixa);
        using var client = ClientFor(app, Guid.NewGuid());

        await Eventually(async () => (await Sinapis(client)).Count > 0);

        Assert.Equal(["2026-11", "2026-10"], caixa.Asked);
        Assert.Equal(
            [
                "sinapi-sp-2026-10-sem-desoneracao",
                "sinapi-ac-2026-10-sem-desoneracao",
                "sinapi-sp-2026-10-com-desoneracao",
                "sinapi-ac-2026-10-com-desoneracao",
                "sinapi-sp-2026-10-sem-encargos",
                "sinapi-ac-2026-10-sem-encargos",
            ],
            (await Sinapis(client)).Select(reference => reference.Id));
        var prices = await client.GetFromJsonAsync<Composition[]>(
            "/api/cost-references/sinapi-ac-2026-10-com-desoneracao/compositions?search=parede", TestContext.Current.CancellationToken);
        Assert.Equal(80m, Assert.Single(prices!).UnitCost);
    }

    [Fact]
    public async Task Refusal_keeps_the_previous_month_and_waits_before_asking_again()
    {
        var database = await api.CreateDatabaseAsync();
        await using (var before = Start(database, new Caixa(("2026-10", File("10/2026")))))
        {
            using var visitor = ClientFor(before, Guid.NewGuid());
            await Eventually(async () => (await Sinapis(visitor)).Count > 0);
        }

        await ExecuteAsync(database, """UPDATE costs.sinapi_checks SET "At" = "At" - interval '7 hours'""");
        var refusing = new Caixa { Refuses = true };
        await using var refused = Start(database, refusing);
        using var client = ClientFor(refused, Guid.NewGuid());
        await Eventually(() => Task.FromResult(!refusing.Asked.IsEmpty));
        var again = new Caixa(("2026-11", File("11/2026")));
        await using var restarted = Start(database, again);
        using var other = ClientFor(restarted, Guid.NewGuid());

        Assert.All(await Sinapis(client), reference => Assert.Equal("2026-10", reference.Month));
        Assert.All(await Sinapis(other), reference => Assert.Equal("2026-10", reference.Month));
        Assert.Equal(["2026-11"], refusing.Asked);
        Assert.Empty(again.Asked);
    }

    [Fact]
    public async Task File_of_another_month_is_not_stored()
    {
        var database = await api.CreateDatabaseAsync();
        var caixa = new Caixa(("2026-11", File("10/2026")));
        await using var app = Start(database, caixa);
        using var client = ClientFor(app, Guid.NewGuid());

        await Eventually(() => Task.FromResult(!caixa.Asked.IsEmpty));

        Assert.Empty(await Sinapis(client));
    }

    private static byte[] File(string month) => Sinapi.Monthly(Sinapi.Workbook(month, allBases: true));

    private static async Task<IReadOnlyList<CostReference>> Sinapis(HttpClient client) =>
        [.. (await client.GetFromJsonAsync<CostReference[]>("/api/cost-references", TestContext.Current.CancellationToken))!
            .Where(reference => !reference.IsFictional)];

    private WebApplicationFactory<Program> Start(string database, Caixa caixa)
    {
        var app = api.Start(database, ("Costs:SinapiUrl", "https://caixa.test/{month}.zip"))
            .WithWebHostBuilder(host => host.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(new Clock());
                services.AddHttpClient<SinapiDownloads>().ConfigurePrimaryHttpMessageHandler(() => caixa);
            }));
        app.StartServer();
        return app;
    }

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Today;
    }

    private sealed class Caixa(params (string Month, byte[] File)[] files) : HttpMessageHandler
    {
        public ConcurrentQueue<string> Asked { get; } = [];

        public bool Refuses { get; init; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var month = Path.GetFileNameWithoutExtension(request.RequestUri!.AbsolutePath);
            Asked.Enqueue(month);
            var file = files.FirstOrDefault(file => file.Month == month).File;
            return Task.FromResult((Refuses, file) switch
            {
                (true, _) => new HttpResponseMessage(HttpStatusCode.TooManyRequests),
                (_, null) => new HttpResponseMessage(HttpStatusCode.NotFound),
                _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(file) },
            });
        }
    }
}

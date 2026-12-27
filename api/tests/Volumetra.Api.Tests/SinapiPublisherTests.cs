using System.Net;
using System.Security.Cryptography;
using System.Text;
using Volumetra.Costs;
using Xunit;
using static Volumetra.Api.Tests.ApiFixture;

namespace Volumetra.Api.Tests;

public sealed class SinapiPublisherTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly Guid Publisher = Guid.NewGuid();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Published_month_is_offered_to_every_visitor_and_the_newest_wins()
    {
        await using var app = await StartAsync();
        using var publisher = ClientFor(app, Publisher);
        using var visitor = ClientFor(app, Guid.NewGuid());

        using var newest = await Publish(publisher, File("11/2026"));
        using var older = await Publish(publisher, File("10/2026"));
        using var again = await Publish(publisher, File("11/2026"));

        Assert.Equal(new PublishedMonth("2026-11", 2, 6), await newest.Content.ReadFromJsonAsync<PublishedMonth>(Cancellation));
        Assert.All([older, again], response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(
            [
                "sinapi-sp-2026-11-sem-desoneracao",
                "sinapi-ac-2026-11-sem-desoneracao",
                "sinapi-sp-2026-11-com-desoneracao",
                "sinapi-ac-2026-11-com-desoneracao",
                "sinapi-sp-2026-11-sem-encargos",
                "sinapi-ac-2026-11-sem-encargos",
            ],
            (await Sinapis(visitor)).Select(reference => reference.Id));
        var prices = await visitor.GetFromJsonAsync<Composition[]>(
            "/api/cost-references/sinapi-ac-2026-10-com-desoneracao/compositions?search=parede", Cancellation);
        Assert.Equal(80m, Assert.Single(prices!).UnitCost);
    }

    [Fact]
    public async Task Only_the_publisher_and_only_the_official_file_are_accepted()
    {
        await using var app = await StartAsync();
        using var publisher = ClientFor(app, Publisher);
        using var visitor = ClientFor(app, Guid.NewGuid());

        using var stranger = await Publish(visitor, File("11/2026"));
        using var other = await Publish(publisher, [1, 2, 3]);

        Assert.Equal(HttpStatusCode.Forbidden, stranger.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, other.StatusCode);
        Assert.Empty(await Sinapis(visitor));
    }

    [Fact]
    public async Task Nobody_publishes_when_no_publisher_is_configured()
    {
        await using var app = api.Start(await api.CreateDatabaseAsync());
        using var client = ClientFor(app, Publisher);

        using var response = await Publish(client, File("11/2026"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static byte[] File(string month) => Sinapi.Monthly(Sinapi.Workbook(month, allBases: true));

    private static async Task<HttpResponseMessage> Publish(HttpClient client, byte[] file)
    {
        using var form = new MultipartFormDataContent { { new ByteArrayContent(file), "file", "SINAPI.zip" } };
        return await client.PostAsync("/api/cost-references/months", form, Cancellation);
    }

    private static async Task<IReadOnlyList<CostReference>> Sinapis(HttpClient client) =>
        [.. (await client.GetFromJsonAsync<CostReference[]>("/api/cost-references", Cancellation))!
            .Where(reference => !reference.IsFictional)];

    private async Task<Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>> StartAsync() =>
        api.Start(await api.CreateDatabaseAsync(), ("Costs:Publisher", Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes(Publisher.ToString())))));
}

using System.Net;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using static Volumetra.Api.Tests.ApiFixture;

namespace Volumetra.Api.Tests;

public sealed class RequestLimitsTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Too_many_requests_from_one_network_are_refused_with_the_time_to_wait()
    {
        await using var app = api.Start(
            await api.CreateDatabaseAsync(),
            ("RequestLimits:PerMinute", "2"),
            ("Cors:AllowedOrigins:0", "https://site.example"));
        using var client = ClientFrom(app, "203.0.113.7");
        client.DefaultRequestHeaders.Add("Origin", "https://site.example");
        using var other = ClientFrom(app, "203.0.113.8");

        await client.GetStringAsync("/version", Cancellation);
        await client.GetStringAsync("/version", Cancellation);
        using var refused = await client.GetAsync("/version", Cancellation);
        using var ofOther = await other.GetAsync("/version", Cancellation);

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.InRange(refused.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);
        Assert.Contains("https://site.example", refused.Headers.GetValues("Access-Control-Allow-Origin"));
        Assert.Equal("too-many-requests", await Code(refused));
        Assert.Equal(HttpStatusCode.OK, ofOther.StatusCode);
    }

    [Fact]
    public async Task Refused_files_also_count_against_the_uploads_of_an_hour()
    {
        await using var app = api.Start(await api.CreateDatabaseAsync(), ("RequestLimits:UploadsPerHour", "2"));
        using var client = ClientFrom(app, "203.0.113.7");

        using var first = await Post(client, "texto"u8.ToArray());
        using var second = await Post(client, "texto"u8.ToArray());
        using var third = await Post(client, "texto"u8.ToArray());

        Assert.Equal(["not-ifc", "not-ifc", "too-many-requests"], [await Code(first), await Code(second), await Code(third)]);
        Assert.Equal("local", await client.GetStringAsync("/version", Cancellation));
    }

    [Fact]
    public async Task Forged_address_before_the_real_one_is_ignored()
    {
        await using var app = api.Start(
            await api.CreateDatabaseAsync(),
            ("RequestLimits:PerMinute", "1"),
            ("ClientAddress:Header", "X-Forwarded-For"));
        using var client = app.CreateClient();

        using var first = await Get("198.51.100.1, 203.0.113.7");
        using var second = await Get("198.51.100.2, 203.0.113.7");

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.TooManyRequests), (first.StatusCode, second.StatusCode));

        async Task<HttpResponseMessage> Get(string forwarded)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/version");
            request.Headers.Add("X-Forwarded-For", forwarded);
            return await client.SendAsync(request, Cancellation);
        }
    }

    private static async Task<string?> Code(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>(Cancellation))!.Extensions["code"]!.ToString();
}

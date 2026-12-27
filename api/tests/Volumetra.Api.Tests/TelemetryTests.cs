using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Trace;
using Volumetra.Models.Importing;
using Xunit;
using static Volumetra.Api.Tests.ApiFixture;

namespace Volumetra.Api.Tests;

public sealed class TelemetryTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Reading_a_file_points_back_to_the_request_that_sent_it()
    {
        var spans = new ConcurrentBag<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name is ImportTelemetry.Name or "Microsoft.AspNetCore",
            Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Add,
        };
        ActivitySource.AddActivityListener(listener);
        await using var app = api.Start(await api.CreateDatabaseAsync());
        using var client = ClientFor(app, Guid.NewGuid());

        var import = await Send(client, Ifcs.Sample);
        await Finished(client, import.Id);
        await Eventually(() => Task.FromResult(ReadingOf(import) is not null));

        var reading = ReadingOf(import)!;
        var upload = Assert.Single(reading.Links).Context;
        Assert.NotEqual(upload.TraceId, reading.TraceId);
        Assert.Contains(spans, span => span.SpanId == upload.SpanId && span.Kind == ActivityKind.Server);
        Assert.Equal((nameof(ImportStatus.Completed), 13), (Tag(reading, "outcome"), Tag(reading, "elements")));

        Activity? ReadingOf(ImportView view) => spans.SingleOrDefault(span => view.Id.Equals(Tag(span, "id")));
        static object? Tag(Activity span, string name) => span.GetTagItem($"volumetra.import.{name}");
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("http://localhost:4318", true)]
    public async Task Telemetry_costs_nothing_when_there_is_nowhere_to_send_it(string endpoint, bool collects)
    {
        await using var app = api.Start(await api.CreateDatabaseAsync(), ("OTEL_EXPORTER_OTLP_ENDPOINT", endpoint));

        Assert.Equal(collects, app.Services.GetService<TracerProvider>() is not null);
    }
}

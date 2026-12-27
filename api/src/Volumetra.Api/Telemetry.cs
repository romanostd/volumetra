using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Volumetra.Api;

internal static class Telemetry
{
    private const string OwnSources = "Volumetra.*";

    private static readonly string[] PlatformMeters =
    [
        "Microsoft.AspNetCore.Hosting",
        "Microsoft.AspNetCore.RateLimiting",
        "Microsoft.AspNetCore.Server.Kestrel",
        "System.Runtime",
        "Npgsql",
    ];

    public static void AddTelemetry(this WebApplicationBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            return;
        }

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(
                "volumetra-api", serviceVersion: builder.Configuration["Revision"] ?? "local"))
            .WithTracing(tracing => tracing
                .AddSource(OwnSources)
                .AddAspNetCoreInstrumentation(http => http.Filter = IsNotProbe)
                .AddNpgsql())
            .WithMetrics(metrics => metrics.AddMeter([OwnSources, .. PlatformMeters]))
            .WithLogging()
            .UseOtlpExporter();
    }

    private static bool IsNotProbe(HttpContext context) => !context.Request.Path.StartsWithSegments("/health");
}

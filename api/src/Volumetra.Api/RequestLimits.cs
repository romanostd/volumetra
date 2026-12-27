using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Volumetra.Common;

namespace Volumetra.Api;

internal sealed class RequestLimitOptions
{
    public int PerMinute { get; init; } = 300;

    public int UploadsPerHour { get; init; } = 40;

    public long MaxBodyBytes { get; init; } = 64 * 1024;
}

internal static class RequestLimits
{
    public static void AddRequestLimits(this WebApplicationBuilder builder)
    {
        var limits = builder.Configuration.GetSection("RequestLimits").Get<RequestLimitOptions>() ?? new();
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = limits.MaxBodyBytes);
        builder.Services.Configure<ForwardedHeadersOptions>(forwarded =>
        {
            forwarded.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
            forwarded.ForwardedForHeaderName = builder.Configuration["ClientAddress:Header"] ?? "X-Forwarded-For";
            forwarded.KnownIPNetworks.Clear();
            forwarded.KnownProxies.Clear();
        });
        builder.Services.AddRateLimiter(limiter =>
        {
            limiter.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                PerNetwork(limits.PerMinute, TimeSpan.FromMinutes(1), _ => true),
                PerNetwork(limits.UploadsPerHour, TimeSpan.FromHours(1), IsUpload));
            limiter.OnRejected = Explain;
        });
    }

    private static PartitionedRateLimiter<HttpContext> PerNetwork(
        int requests, TimeSpan window, Func<HttpContext, bool> counts) =>
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
            ClientNetwork.Of(context) is { } network && counts(context)
                ? RateLimitPartition.GetFixedWindowLimiter(
                    network, _ => new() { PermitLimit = requests, Window = window })
                : RateLimitPartition.GetNoLimiter(""));

    private static bool IsUpload(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>() is not null;

    private static async ValueTask Explain(OnRejectedContext rejection, CancellationToken cancellation)
    {
        var response = rejection.HttpContext.Response;
        if (!rejection.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
        {
            response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return;
        }

        response.StatusCode = StatusCodes.Status429TooManyRequests;
        response.Headers.RetryAfter = Math.Ceiling(wait.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        await TypedResults.Problem(
            statusCode: StatusCodes.Status429TooManyRequests,
            title: "Muitos pedidos em pouco tempo",
            extensions: new Dictionary<string, object?> { ["code"] = "too-many-requests" })
            .ExecuteAsync(rejection.HttpContext);
    }
}

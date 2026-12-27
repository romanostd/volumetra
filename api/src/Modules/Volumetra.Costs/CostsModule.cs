using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Npgsql;
using Volumetra.Common;

namespace Volumetra.Costs;

public static class CostsModule
{
    public static IServiceCollection AddCostsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(PublishedReferences.Load(configuration["Costs:References"] ?? PublishedReferences.DefaultDirectory));
        services.Configure<CostOptions>(configuration.GetSection("Costs"));
        services.AddDbContextFactory<CostsDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<NpgsqlDataSource>(),
            postgres => postgres.MigrationsHistoryTable("migrations", CostsDbContext.Schema)));
        services.AddSingleton<DatabaseSchema<CostsDbContext>>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(provider => new CostReferences(
            provider.GetRequiredService<IDbContextFactory<CostsDbContext>>(),
            provider.GetRequiredService<DatabaseSchema<CostsDbContext>>(),
            provider.GetRequiredService<PublishedReferences>(),
            provider.GetRequiredService<SinapiMonths>(),
            provider.GetRequiredService<IOptions<CostOptions>>(),
            provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<CostTelemetry>();
        services.AddSingleton<SinapiMonths>();
        services.TryAddSingleton<HeavyWork>();
        services.AddSingleton<SinapiPublisher>();
        services.AddHostedService<ExpiredReferencesCleanup>();
        return services.AddRateLimiter(limiter => limiter.AddConcurrencyLimiter(CostEndpoints.UploadPolicy, options =>
        {
            options.PermitLimit = 1;
            options.QueueLimit = 5;
        }));
    }

    public static IEndpointRouteBuilder MapCostsModule(this IEndpointRouteBuilder routes)
    {
        CostEndpoints.Map(routes, routes.ServiceProvider.GetRequiredService<IOptions<CostOptions>>().Value);
        return routes;
    }
}

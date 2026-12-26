using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Npgsql;
using Volumetra.Models.Ifc;
using Volumetra.Models.Importing;

namespace Volumetra.Models;

/// <summary>Modelos: recebe arquivos IFC e lê os elementos deles.</summary>
public static class ModelsModule
{
    public static IServiceCollection AddModelsModule(this IServiceCollection services, IConfiguration configuration)
    {
        // Falha na subida: descobrir isso no primeiro envio seria tarde.
        IfcElementReader.RequireCultureData();

        services.Configure<ImportOptions>(configuration.GetSection("Imports"));
        services.AddDbContextFactory<ModelsDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<NpgsqlDataSource>(),
            postgres => postgres.MigrationsHistoryTable("migrations", ModelsDbContext.Schema)));
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ModelsSchema>();
        services.AddSingleton<ImportUpdates>();
        services.AddHostedService<ImportWorker>();
        // Conferir um envio ocupa memória e a única fração de CPU; os demais esperam a vez.
        return services.AddRateLimiter(limiter => limiter.AddConcurrencyLimiter(ImportEndpoints.UploadPolicy, options =>
        {
            options.PermitLimit = 1;
            options.QueueLimit = 10;
        }));
    }

    public static IEndpointRouteBuilder MapModelsModule(this IEndpointRouteBuilder routes)
    {
        ImportEndpoints.Map(routes, routes.ServiceProvider.GetRequiredService<IOptions<ImportOptions>>().Value);
        return routes;
    }

    /// <summary>Lê um IFC do disco e escreve os elementos em JSON, como a API os devolve.</summary>
    public static async Task WriteElementsAsync(string path, Stream output)
    {
        await using var file = File.OpenRead(path);
        var inspection = await IfcInspector.InspectAsync(file, long.MaxValue, CancellationToken.None);
        if (inspection.Rejection is { } rejection)
        {
            throw new InvalidDataException($"{path}: {rejection}, linha {inspection.Line}.");
        }

        file.Position = 0;
        var content = IfcElementReader.Read(file, inspection.Schema, inspection.Size);
        if (content.Problems > 0)
        {
            throw new InvalidDataException($"{path}: {content.Problems} trechos não puderam ser lidos.");
        }

        await JsonSerializer.SerializeAsync(output, content.Elements, JsonSerializerOptions.Web);
    }
}

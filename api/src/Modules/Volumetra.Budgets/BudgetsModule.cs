using System.Text.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Volumetra.Common;
using Volumetra.Costs;
using Volumetra.Takeoff;

namespace Volumetra.Budgets;

public static class BudgetsModule
{
    public static IServiceCollection AddBudgetsModule(this IServiceCollection services)
    {
        services.AddDbContextFactory<BudgetsDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<NpgsqlDataSource>(),
            postgres => postgres.MigrationsHistoryTable("migrations", BudgetsDbContext.Schema)));
        services.AddScoped<BudgetStore>();
        services.AddScoped<BudgetEditor>();
        return services.AddSingleton<DatabaseSchema<BudgetsDbContext>>();
    }

    public static IEndpointRouteBuilder MapBudgetsModule(this IEndpointRouteBuilder routes)
    {
        BudgetEndpoints.Map(routes);
        return routes;
    }

    public static Budget CalculateFile(IReadOnlyList<ModelTakeoffEntry> models, string choicesJson, PublishedReferences references)
    {
        var file = JsonSerializer.Deserialize<ChoicesFile>(choicesJson, JsonSerializerOptions.Web)
            ?? throw new InvalidDataException("O arquivo de escolhas está vazio.");
        var prices = references.Find(file.Reference)
            ?? throw new InvalidDataException($"A referência {file.Reference} não existe.");
        var budget = BudgetCalculator.Calculate(models, prices, file.Items);
        return budget.Items.All(item => item.Issue is null)
            ? budget
            : throw new InvalidDataException("Há escolhas que não valem para este modelo ou esta referência.");
    }

    private sealed record ChoicesFile(string Reference, IReadOnlyList<BudgetChoice> Items);
}

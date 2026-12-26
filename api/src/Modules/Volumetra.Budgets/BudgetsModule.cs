using Microsoft.Extensions.DependencyInjection;

namespace Volumetra.Budgets;

/// <summary>Orçamentos: liga quantitativos a custos e calcula os totais.</summary>
public static class BudgetsModule
{
    public static IServiceCollection AddBudgetsModule(this IServiceCollection services) => services;
}

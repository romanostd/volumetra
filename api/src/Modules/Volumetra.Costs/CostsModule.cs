using Microsoft.Extensions.DependencyInjection;

namespace Volumetra.Costs;

/// <summary>Custos: referências de preço versionadas por UF e mês.</summary>
public static class CostsModule
{
    public static IServiceCollection AddCostsModule(this IServiceCollection services) => services;
}

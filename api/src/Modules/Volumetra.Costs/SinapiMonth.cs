using System.Globalization;

namespace Volumetra.Costs;

internal sealed record SinapiService(string Code, string Description, string Unit);

internal sealed record SinapiCatalogue(
    string Month, string? Issued, IReadOnlyList<SinapiService> Services, Breakdown? Breakdown);

internal sealed record SinapiPrices(string State, SinapiBasis Basis, IReadOnlyList<decimal?> Costs);

internal sealed record SinapiMonth(SinapiCatalogue Catalogue, IReadOnlyList<SinapiPrices> Prices);

internal static class SinapiReference
{
    private const string Page = "https://www.caixa.gov.br/sinapi";

    public static string IdOf(string state, string month, SinapiBasis basis) =>
        $"sinapi-{state.ToLowerInvariant()}-{month}-{SlugOf(basis)}";

    public static CostReference Describe(string state, string month, SinapiBasis basis, string? issued) => new(
        IdOf(state, month, basis),
        "SINAPI",
        state,
        month,
        DescriptionOf(basis),
        issued is null ? "Fonte: CAIXA, SINAPI" : $"Fonte: CAIXA, SINAPI, emitido em {issued}",
        Page,
        false);

    public static ReferenceFile FileOf(SinapiCatalogue catalogue, SinapiPrices prices) => new(
        Describe(prices.State, catalogue.Month, prices.Basis, catalogue.Issued),
        [.. catalogue.Services.Zip(prices.Costs, (service, cost) =>
            new Composition(service.Code, service.Description, service.Unit, cost))],
        catalogue.Breakdown);

    public static string MonthOf(DateOnly date) => date.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    private static string SlugOf(SinapiBasis basis) => basis switch
    {
        SinapiBasis.WithoutRelief => "sem-desoneracao",
        SinapiBasis.WithRelief => "com-desoneracao",
        SinapiBasis.WithoutCharges => "sem-encargos",
        _ => throw new ArgumentOutOfRangeException(nameof(basis), basis, null),
    };

    private static string DescriptionOf(SinapiBasis basis) => basis switch
    {
        SinapiBasis.WithoutRelief => "encargos sociais sem desoneração",
        SinapiBasis.WithRelief => "encargos sociais com desoneração",
        SinapiBasis.WithoutCharges => "sem encargos sociais",
        _ => throw new ArgumentOutOfRangeException(nameof(basis), basis, null),
    };
}

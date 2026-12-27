using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volumetra.Common;

namespace Volumetra.Costs;

internal sealed partial class SinapiUpdater(
    SinapiDownloads downloads,
    SinapiMonths months,
    CostTelemetry telemetry,
    HeavyWork heavyWork,
    IOptions<CostOptions> options,
    TimeProvider clock,
    ILogger<SinapiUpdater> logger) : BackgroundService
{
    private const int MonthsToLookBack = 3;

    private static readonly TimeSpan Tick = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!downloads.IsEnabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(Tick, clock);
        do
        {
            try
            {
                await UpdateAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                LogFailure(exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task UpdateAsync(CancellationToken cancellation)
    {
        var latest = await months.LatestAsync(cancellation);
        var missing = Candidates().Where(month => string.CompareOrdinal(month, latest) > 0).ToList();
        if (missing.Count == 0 || !await months.TryStartCheckAsync(options.Value.SinapiCheckInterval, cancellation))
        {
            return;
        }

        foreach (var month in missing)
        {
            await using var file = await downloads.FindAsync(month, cancellation);
            if (file is null)
            {
                continue;
            }

            await heavyWork.RunAsync(() => ImportAsync(month, file, cancellation), cancellation);
            return;
        }
    }

    private async Task<string> ImportAsync(string month, Stream file, CancellationToken cancellation)
    {
        var read = await Task.Run(
            () => telemetry.Reading(file.Length, () => SinapiWorkbook.ReadMonth(file)), cancellation);
        if (read.Catalogue.Month != month)
        {
            throw new InvalidDataException($"O arquivo de {month} traz os preços de {read.Catalogue.Month}.");
        }

        await months.SaveAsync(read, cancellation);
        LogImported(month, read.Catalogue.Services.Count, read.Prices.Count);
        return month;
    }

    private IEnumerable<string> Candidates()
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        return Enumerable.Range(1, MonthsToLookBack).Select(back => SinapiReference.MonthOf(today.AddMonths(-back)));
    }

    [LoggerMessage(LogLevel.Information, "SINAPI de {Month} gravado: {Services} composições em {Tables} tabelas.")]
    private partial void LogImported(string month, int services, int tables);

    [LoggerMessage(LogLevel.Warning, "Não foi possível buscar o SINAPI do mês; a tabela anterior continua valendo.")]
    private partial void LogFailure(Exception exception);
}

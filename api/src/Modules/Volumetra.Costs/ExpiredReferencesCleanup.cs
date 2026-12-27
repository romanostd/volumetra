using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Volumetra.Costs;

internal sealed partial class ExpiredReferencesCleanup(
    CostReferences references,
    IOptions<CostOptions> options,
    TimeProvider clock,
    ILogger<ExpiredReferencesCleanup> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.CleanupInterval, clock);
        do
        {
            try
            {
                await references.DeleteExpiredAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                LogFailure(exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(LogLevel.Warning, "Não foi possível apagar as tabelas de preço vencidas.")]
    private partial void LogFailure(Exception exception);
}

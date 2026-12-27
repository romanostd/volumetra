using System.IO.Compression;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Volumetra.Common;
using Volumetra.Models.Ifc;

namespace Volumetra.Models.Importing;

internal sealed partial class ImportWorker(
    ImportQueue queue,
    DatabaseSchema<ModelsDbContext> schema,
    ImportUpdates updates,
    ImportTelemetry telemetry,
    HeavyWork heavyWork,
    TimeProvider clock,
    ILogger<ImportWorker> logger) : BackgroundService
{
    private const int ProgressStepPercent = 2;

    private static readonly TimeSpan FirstRetry = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan LongestRetry = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan SaveDeadline = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan ReleaseDeadline = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retry = FirstRetry;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                TimeSpan wait;
                try
                {
                    wait = await heavyWork.RunAsync(() => ProcessNextAsync(stoppingToken), stoppingToken);
                    retry = FirstRetry;
                }
                catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
                {
                    LogRetry(exception, retry);
                    wait = retry;
                    retry = TimeSpan.FromTicks(Math.Min(retry.Ticks * 2, LongestRetry.Ticks));
                }

                if (wait > TimeSpan.Zero)
                {
                    await updates.WaitForWork(wait, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    private async Task<TimeSpan> ProcessNextAsync(CancellationToken stopping)
    {
        await schema.EnsureAsync(stopping);
        var (job, waitBeforeNext) = await queue.TakeNextAsync(stopping);
        if (job is not null)
        {
            await ProcessAsync(job, stopping);
        }

        return waitBeforeNext;
    }

    private async Task ProcessAsync(ImportJob job, CancellationToken stopping)
    {
        using var reading = telemetry.StartReading(job, clock.GetUtcNow());
        var started = clock.GetTimestamp();
        using var ownership = CancellationTokenSource.CreateLinkedTokenSource(stopping);
        var renewal = KeepLeaseAsync(job, ownership);
        var outcome = await Task.Run(() => Read(job, ownership.Token), CancellationToken.None);
        await ownership.CancelAsync();
        await renewal;
        telemetry.FinishedReading(reading, outcome, clock.GetElapsedTime(started));

        if (outcome is not null)
        {
            await FinishAsync(job, outcome);
        }
        else if (stopping.IsCancellationRequested)
        {
            await ReleaseAsync(job);
        }
    }

    private ImportOutcome? Read(ImportJob job, CancellationToken cancellation)
    {
        try
        {
            using var gzip = new GZipStream(new MemoryStream(job.Gzip), CompressionMode.Decompress);
            using var ifc = new ObservedStream(gzip, ReportProgress(job, cancellation));
            return new(IfcElementReader.Read(ifc, job.Schema, job.Size));
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (OutOfMemoryException exception)
        {
            LogFailed(exception, job.Id);
            return new(null, ImportFailure.TooComplex);
        }
        catch (Exception exception)
        {
            LogFailed(exception, job.Id);
            return new(null, ImportFailure.Unreadable);
        }
    }

    private Action<long> ReportProgress(ImportJob job, CancellationToken cancellation)
    {
        var shown = 0;
        return read =>
        {
            cancellation.ThrowIfCancellationRequested();
            var percent = (int)(read * 100 / job.Size);
            if (percent >= shown + ProgressStepPercent)
            {
                shown = percent;
                updates.Publish(job.View with { Progress = percent });
            }
        };
    }

    private async Task KeepLeaseAsync(ImportJob job, CancellationTokenSource ownership)
    {
        using var timer = new PeriodicTimer(queue.RenewalInterval, clock);
        try
        {
            while (await timer.WaitForNextTickAsync(ownership.Token))
            {
                try
                {
                    if (!await queue.RenewAsync(job, ownership.Token))
                    {
                        await ownership.CancelAsync();
                    }
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    LogRenewal(exception, job.Id);
                }
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
    }

    private async Task FinishAsync(ImportJob job, ImportOutcome outcome)
    {
        using var deadline = new CancellationTokenSource(SaveDeadline);
        if (await queue.FinishAsync(job, outcome, deadline.Token) is { } status)
        {
            LogFinished(job.Id, status, job.Attempt);
        }
        else
        {
            LogDiscarded(job.Id, job.Attempt);
        }
    }

    private async Task ReleaseAsync(ImportJob job)
    {
        using var deadline = new CancellationTokenSource(ReleaseDeadline);
        try
        {
            await queue.ReleaseAsync(job, deadline.Token);
        }
        catch (Exception exception)
        {
            LogRenewal(exception, job.Id);
        }
    }

    [LoggerMessage(LogLevel.Warning, "A fila de importações parou; nova tentativa em {Wait}.")]
    private partial void LogRetry(Exception exception, TimeSpan wait);

    [LoggerMessage(LogLevel.Warning, "Não foi possível ler a importação {Id}.")]
    private partial void LogFailed(Exception exception, Guid id);

    [LoggerMessage(LogLevel.Information, "Importação {Id} terminou como {Status} na tentativa {Attempt}.")]
    private partial void LogFinished(Guid id, ImportStatus status, int attempt);

    [LoggerMessage(LogLevel.Warning, "Resultado da importação {Id} descartado: a tentativa {Attempt} perdeu a reserva.")]
    private partial void LogDiscarded(Guid id, int attempt);

    [LoggerMessage(LogLevel.Warning, "Não foi possível atualizar a reserva da importação {Id}.")]
    private partial void LogRenewal(Exception exception, Guid id);
}

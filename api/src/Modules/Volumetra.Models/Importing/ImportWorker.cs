using System.IO.Compression;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Volumetra.Models.Ifc;

namespace Volumetra.Models.Importing;

/// <summary>
/// Processa uma importação por vez. Consulta o banco ao subir, ao receber um envio e na hora de uma
/// reserva ou retenção vencer; no resto do tempo espera, para o Neon e a API poderem dormir.
/// </summary>
internal sealed partial class ImportWorker(
    IDbContextFactory<ModelsDbContext> contexts,
    ModelsSchema schema,
    ImportUpdates updates,
    IOptions<ImportOptions> options,
    TimeProvider clock,
    ILogger<ImportWorker> logger) : BackgroundService
{
    private static readonly TimeSpan FirstRetry = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan LongestRetry = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan LongestWait = TimeSpan.FromDays(1);

    private sealed record Job(Guid Id, int Attempt, string Schema, long Size, byte[] Gzip, ImportView View);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retry = FirstRetry;
        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan wait;
            try
            {
                await schema.EnsureAsync(stoppingToken);
                wait = await ProcessNext(stoppingToken);
                retry = FirstRetry;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // Quase sempre é o banco fora do ar. O trabalho está salvo; esperar é seguro.
                LogRetry(exception, retry);
                wait = retry;
                retry = TimeSpan.FromTicks(Math.Min(retry.Ticks * 2, LongestRetry.Ticks));
            }

            if (wait > TimeSpan.Zero)
            {
                try
                {
                    await updates.WaitForWork(wait, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }

    /// <returns>Quanto esperar antes de olhar o banco de novo.</returns>
    private async Task<TimeSpan> ProcessNext(CancellationToken stopping)
    {
        await using (var context = await contexts.CreateDbContextAsync(stopping))
        {
            var now = clock.GetUtcNow();
            await context.Imports.Where(import => import.ExpiresAt <= now).ExecuteDeleteAsync(stopping);

            var next = await context.Imports
                .Where(import => import.Status == ImportStatus.Processing || import.Status == ImportStatus.Queued)
                .OrderBy(import => import.Status == ImportStatus.Processing ? 0 : 1)
                .ThenBy(import => import.CreatedAt)
                .FirstOrDefaultAsync(stopping);
            if (next is null)
            {
                var expiry = await context.Imports.MinAsync(import => (DateTimeOffset?)import.ExpiresAt, stopping);
                return Until(expiry ?? DateTimeOffset.MaxValue, now);
            }

            if (next.LeaseUntil > now)
            {
                // A versão anterior ainda está no ar durante a publicação, ou caiu há pouco.
                return Until(next.LeaseUntil.Value, now);
            }

            var started = next.TryStart(now, options.Value.Lease);
            if (!started)
            {
                await context.Files.Where(file => file.ImportId == next.Id).ExecuteDeleteAsync(stopping);
            }

            try
            {
                await context.SaveChangesAsync(stopping);
            }
            catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException
                || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Outra instância reservou primeiro; a próxima volta vê a reserva dela.
                return TimeSpan.FromSeconds(1);
            }

            updates.Publish(ImportView.From(next));
            if (!started)
            {
                return TimeSpan.Zero;
            }

            var gzip = await context.Files
                .Where(file => file.ImportId == next.Id)
                .Select(file => file.Gzip)
                .SingleAsync(stopping);
            await Process(new(next.Id, next.Attempt, next.Schema, next.SizeBytes, gzip, ImportView.From(next)), stopping);
        }

        return TimeSpan.Zero;
    }

    private async Task Process(Job job, CancellationToken stopping)
    {
        using var lost = CancellationTokenSource.CreateLinkedTokenSource(stopping);
        var renewal = RenewLease(job, lost);
        IfcContent? content = null;
        ImportFailure? failure = null;
        try
        {
            content = await Task.Run(() => Read(job, lost.Token), CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // Parada ou reserva perdida: quem ficar com a importação recomeça.
        }
        catch (OutOfMemoryException exception)
        {
            LogFailed(exception, job.Id);
            failure = ImportFailure.TooComplex;
        }
        catch (Exception exception)
        {
            LogFailed(exception, job.Id);
            failure = ImportFailure.Unreadable;
        }

        await lost.CancelAsync();
        await renewal;
        if (content is null && failure is null)
        {
            if (stopping.IsCancellationRequested)
            {
                await Release(job);
            }

            return;
        }

        // Mesmo durante a parada, o que já foi calculado merece ser salvo.
        using var saving = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await Save(job, content, failure, saving.Token);
    }

    private IfcContent Read(Job job, CancellationToken cancellation)
    {
        var shown = 0;
        using var gzip = new GZipStream(new MemoryStream(job.Gzip), CompressionMode.Decompress);
        using var ifc = new ObservedStream(
            gzip,
            read =>
            {
                cancellation.ThrowIfCancellationRequested();
                var percent = (int)(read * 100 / job.Size);
                if (percent >= shown + 2)
                {
                    shown = percent;
                    updates.Publish(job.View with { Progress = percent });
                }
            });
        return IfcElementReader.Read(ifc, job.Schema, job.Size);
    }

    private async Task Save(Job job, IfcContent? content, ImportFailure? failure, CancellationToken cancellation)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellation);
        var import = await context.Imports.SingleOrDefaultAsync(
            import => import.Id == job.Id
                && import.Attempt == job.Attempt
                && import.Status == ImportStatus.Processing,
            cancellation);
        if (import is null)
        {
            LogDiscarded(job.Id, job.Attempt);
            return;
        }

        if (content is not null)
        {
            import.Complete(
                content.Elements.Count,
                content.Elements.Count(element => element.Quantities.Count > 0),
                content.Problems);
            context.Add(new ImportResult(job.Id, JsonSerializer.Serialize(content.Elements, JsonSerializerOptions.Web)));
        }
        else
        {
            import.Fail(failure!.Value);
        }

        // O IFC não é mais necessário: o 3D fica no navegador de quem enviou.
        context.Attach(new ImportFile(job.Id, [])).State = EntityState.Deleted;
        await context.SaveChangesAsync(cancellation);
        updates.Publish(ImportView.From(import));
        LogFinished(job.Id, import.Status, job.Attempt);
    }

    private async Task RenewLease(Job job, CancellationTokenSource lost)
    {
        var lease = options.Value.Lease;
        using var timer = new PeriodicTimer(lease / 4, clock);
        try
        {
            while (await timer.WaitForNextTickAsync(lost.Token))
            {
                try
                {
                    await using var context = await contexts.CreateDbContextAsync(lost.Token);
                    var until = clock.GetUtcNow() + lease;
                    var renewed = await Current(context, job)
                        .ExecuteUpdateAsync(set => set.SetProperty(import => import.LeaseUntil, until), lost.Token);
                    if (renewed == 0)
                    {
                        await lost.CancelAsync();
                    }
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    LogRenewal(exception, job.Id); // ainda há três chances antes de a reserva vencer
                }
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
    }

    /// <summary>Parada normal, como numa publicação: a próxima instância não precisa esperar a reserva vencer.</summary>
    private async Task Release(Job job)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            await using var context = await contexts.CreateDbContextAsync(deadline.Token);
            await Current(context, job).ExecuteUpdateAsync(
                set => set
                    .SetProperty(import => import.Status, ImportStatus.Queued)
                    .SetProperty(import => import.LeaseUntil, (DateTimeOffset?)null),
                deadline.Token);
        }
        catch (Exception exception)
        {
            LogRenewal(exception, job.Id);
        }
    }

    private static IQueryable<Import> Current(ModelsDbContext context, Job job) =>
        context.Imports.Where(import => import.Id == job.Id
            && import.Attempt == job.Attempt
            && import.Status == ImportStatus.Processing);

    private static TimeSpan Until(DateTimeOffset moment, DateTimeOffset now)
    {
        var wait = moment - now;
        return wait > LongestWait ? LongestWait : wait;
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

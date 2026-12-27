using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Volumetra.Models.Ifc;

namespace Volumetra.Models.Importing;

internal sealed record ImportJob(Guid Id, int Attempt, string Schema, long Size, byte[] Gzip, ImportView View, DateTimeOffset CreatedAt, string? TraceParent);

internal sealed record QueueTurn(ImportJob? Job, TimeSpan WaitBeforeNext);

internal sealed record ImportOutcome(IfcContent? Content, ImportFailure? Failure = null);

internal sealed class ImportQueue(
    IDbContextFactory<ModelsDbContext> contexts,
    ImportUpdates updates,
    IOptions<ImportOptions> options,
    TimeProvider clock)
{
    private static readonly TimeSpan LongestWait = TimeSpan.FromDays(1);
    private static readonly TimeSpan WaitAfterLosingTheRace = TimeSpan.FromSeconds(1);

    public TimeSpan RenewalInterval => options.Value.Lease / 4;

    public async Task<QueueTurn> TakeNextAsync(CancellationToken cancellation)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellation);
        var now = clock.GetUtcNow();
        await context.DeleteExpiredAsync(now, cancellation);

        var next = await FindNextAsync(context, cancellation);
        if (next is null)
        {
            return new(null, Until(await context.NextExpiryAsync(cancellation) ?? DateTimeOffset.MaxValue, now));
        }

        if (next.LeaseUntil > now)
        {
            return new(null, Until(next.LeaseUntil.Value, now));
        }

        var started = next.TryStart(now, options.Value.Lease);
        if (!started)
        {
            await context.Files.Where(file => file.ImportId == next.Id).ExecuteDeleteAsync(cancellation);
        }

        try
        {
            await context.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateException exception) when (WasTakenByAnotherInstance(exception))
        {
            return new(null, WaitAfterLosingTheRace);
        }

        var view = ImportView.From(next);
        updates.Publish(view);
        if (!started)
        {
            return new(null, TimeSpan.Zero);
        }

        var gzip = await context.Files
            .Where(file => file.ImportId == next.Id)
            .Select(file => file.Gzip)
            .SingleAsync(cancellation);
        return new(new(next.Id, next.Attempt, next.Schema, next.SizeBytes, gzip, view, next.CreatedAt, next.TraceParent), TimeSpan.Zero);
    }

    public async Task<bool> RenewAsync(ImportJob job, CancellationToken cancellation)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellation);
        var until = clock.GetUtcNow() + options.Value.Lease;
        var renewed = await OwnedBy(job, context)
            .ExecuteUpdateAsync(set => set.SetProperty(import => import.LeaseUntil, until), cancellation);
        return renewed > 0;
    }

    public async Task ReleaseAsync(ImportJob job, CancellationToken cancellation)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellation);
        await OwnedBy(job, context).ExecuteUpdateAsync(
            set => set
                .SetProperty(import => import.Status, ImportStatus.Queued)
                .SetProperty(import => import.LeaseUntil, (DateTimeOffset?)null),
            cancellation);
    }

    public async Task<ImportStatus?> FinishAsync(ImportJob job, ImportOutcome outcome, CancellationToken cancellation)
    {
        while (true)
        {
            try
            {
                return await SaveOutcomeAsync(job, outcome, cancellation);
            }
            catch (DbUpdateConcurrencyException)
            {
                cancellation.ThrowIfCancellationRequested();
            }
        }
    }

    private async Task<ImportStatus?> SaveOutcomeAsync(ImportJob job, ImportOutcome outcome, CancellationToken cancellation)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellation);
        var import = await OwnedBy(job, context).SingleOrDefaultAsync(cancellation);
        if (import is null)
        {
            return null;
        }

        if (outcome.Content is { } content)
        {
            import.Complete(content.Elements.Count, content.Problems);
            context.Add(new ImportResult(job.Id, JsonSerializer.Serialize(content.Elements, JsonSerializerOptions.Web)));
        }
        else
        {
            import.Fail(outcome.Failure!.Value);
        }

        context.Attach(new ImportFile(job.Id, [])).State = EntityState.Deleted;
        await context.SaveChangesAsync(cancellation);
        updates.Publish(ImportView.From(import));
        return import.Status;
    }

    private static Task<Import?> FindNextAsync(ModelsDbContext context, CancellationToken cancellation) =>
        context.Imports
            .Where(import => import.Status == ImportStatus.Processing || import.Status == ImportStatus.Queued)
            .OrderBy(import => import.Status == ImportStatus.Processing ? 0 : 1)
            .ThenBy(import => import.CreatedAt)
            .FirstOrDefaultAsync(cancellation);

    private static IQueryable<Import> OwnedBy(ImportJob job, ModelsDbContext context) =>
        context.Imports.Where(import => import.Id == job.Id
            && import.Attempt == job.Attempt
            && import.Status == ImportStatus.Processing);

    private static bool WasTakenByAnotherInstance(DbUpdateException exception) =>
        exception is DbUpdateConcurrencyException
        || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static TimeSpan Until(DateTimeOffset moment, DateTimeOffset now)
    {
        var wait = moment - now;
        return wait > LongestWait ? LongestWait : wait;
    }
}

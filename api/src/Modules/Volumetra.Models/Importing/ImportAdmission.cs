using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Volumetra.Models.Ifc;

namespace Volumetra.Models.Importing;

internal enum AdmissionOutcome
{
    Created,
    AlreadySent,
    VisitorLimitReached,
    NetworkLimitReached,
    DailyLimitReached,
}

internal sealed record Admission(AdmissionOutcome Outcome, ImportView? Import = null);

internal sealed record Sender(Guid Visitor, string? Network);

internal sealed class ImportAdmission(
    ModelsDbContext context,
    ImportUpdates updates,
    NetworkPseudonym pseudonym,
    IOptions<ImportOptions> options,
    TimeProvider clock)
{
    private const long SingleAdmissionLock = 0x564F4C55;
    private const int LongestFileName = 200;

    public async Task<Admission> AdmitAsync(
        Sender sender, IFormFile file, IfcInspection inspection, CancellationToken cancellation)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellation);
        await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({SingleAdmissionLock})", cancellation);
        var networkHash = pseudonym.Of(sender.Network);
        var now = clock.GetUtcNow();
        await context.DeleteExpiredAsync(now, cancellation);

        if (await FindReusableAsync(sender.Visitor, inspection.Hash, cancellation) is { } existing)
        {
            return new(AdmissionOutcome.AlreadySent, ImportView.From(existing));
        }

        if (await ReachedLimitAsync(sender.Visitor, networkHash, inspection.Size, cancellation) is { } limit)
        {
            return new(limit);
        }

        var created = await SaveAsync(sender.Visitor, networkHash, file, inspection, now, cancellation);
        await transaction.CommitAsync(cancellation);
        updates.SignalWork();
        return new(AdmissionOutcome.Created, ImportView.From(created));
    }

    private async Task<Import?> FindReusableAsync(Guid visitor, string hash, CancellationToken cancellation)
    {
        var existing = await context.Imports.AsNoTracking().SingleOrDefaultAsync(
            import => import.VisitorId == visitor && import.ContentHash == hash, cancellation);
        if (existing is not { IsOutdated: true })
        {
            return existing;
        }

        await context.Imports.Where(import => import.Id == existing.Id).ExecuteDeleteAsync(cancellation);
        return null;
    }

    private async Task<AdmissionOutcome?> ReachedLimitAsync(
        Guid visitor, string? networkHash, long size, CancellationToken cancellation)
    {
        var sizes = await context.Imports
            .Where(import => import.VisitorId == visitor)
            .Select(import => import.SizeBytes)
            .ToListAsync(cancellation);
        if (sizes.Count >= options.Value.PerVisitor || sizes.Sum() + size > options.Value.PerVisitorBytes)
        {
            return AdmissionOutcome.VisitorLimitReached;
        }

        if (networkHash is not null
            && await context.Imports.CountAsync(import => import.NetworkHash == networkHash, cancellation) >= options.Value.PerNetwork)
        {
            return AdmissionOutcome.NetworkLimitReached;
        }

        var ofEveryone = await context.Imports.CountAsync(cancellation);
        return ofEveryone >= options.Value.PerDay ? AdmissionOutcome.DailyLimitReached : null;
    }

    private async Task<Import> SaveAsync(
        Guid visitor,
        string? networkHash,
        IFormFile file,
        IfcInspection inspection,
        DateTimeOffset now,
        CancellationToken cancellation)
    {
        var import = new Import(
            visitor,
            networkHash,
            Activity.Current?.Id,
            ShortName(file.FileName),
            inspection.Hash,
            inspection.Schema,
            inspection.Size,
            now,
            options.Value.Retention);
        using var content = new MemoryStream((int)file.Length);
        await file.CopyToAsync(content, cancellation);
        context.Add(import);
        context.Add(new ImportFile(import.Id, content.ToArray()));
        await context.SaveChangesAsync(cancellation);
        return import;
    }

    private static string ShortName(string fileName)
    {
        var name = Path.GetFileName(fileName);
        return name.Length <= LongestFileName ? name : name[..LongestFileName];
    }
}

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
    StorageFull,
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
        await context.LockVisitorAsync(sender.Visitor, cancellation);
        await context.DeleteExpiredAsync(now, cancellation);

        if (await context.Imports.SingleOrDefaultAsync(
            import => import.VisitorId == sender.Visitor && import.ContentHash == inspection.Hash, cancellation) is { } existing)
        {
            if (existing.IsOutdated)
            {
                await ReadAgainAsync(existing, file, now, cancellation);
                await transaction.CommitAsync(cancellation);
                updates.SignalWork();
            }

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

    private async Task ReadAgainAsync(Import import, IFormFile file, DateTimeOffset now, CancellationToken cancellation)
    {
        await context.Results.Where(result => result.ImportId == import.Id).ExecuteDeleteAsync(cancellation);
        import.ReadAgain(now);
        context.Add(new ImportFile(import.Id, await ContentOf(file, cancellation)));
        await context.SaveChangesAsync(cancellation);
    }

    private async Task<AdmissionOutcome?> ReachedLimitAsync(
        Guid visitor, string? networkHash, long size, CancellationToken cancellation)
    {
        var sizes = await context.Uploads
            .Where(upload => upload.VisitorId == visitor)
            .Select(upload => upload.SizeBytes)
            .ToListAsync(cancellation);
        if (sizes.Count >= options.Value.PerVisitor || sizes.Sum() + size > options.Value.PerVisitorBytes)
        {
            return AdmissionOutcome.VisitorLimitReached;
        }

        if (networkHash is not null
            && await context.Uploads.CountAsync(upload => upload.NetworkHash == networkHash, cancellation) >= options.Value.PerNetwork)
        {
            return AdmissionOutcome.NetworkLimitReached;
        }

        if (await context.Uploads.CountAsync(cancellation) >= options.Value.PerDay)
        {
            return AdmissionOutcome.DailyLimitReached;
        }

        return await context.StoredBytesAsync(cancellation) >= options.Value.StoredBytes ? AdmissionOutcome.StorageFull : null;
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
            Activity.Current?.Id,
            ShortName(file.FileName),
            inspection.Hash,
            inspection.Schema,
            inspection.Size,
            now,
            options.Value.Retention);
        context.Add(import);
        context.Add(new ImportFile(import.Id, await ContentOf(file, cancellation)));
        context.Add(new Upload(Guid.CreateVersion7(), visitor, networkHash, inspection.Size, now + options.Value.Window));
        await context.SaveChangesAsync(cancellation);
        return import;
    }

    private static async Task<byte[]> ContentOf(IFormFile file, CancellationToken cancellation)
    {
        using var content = new MemoryStream((int)file.Length);
        await file.CopyToAsync(content, cancellation);
        return content.ToArray();
    }

    private static string ShortName(string fileName)
    {
        var name = Path.GetFileName(fileName);
        return name.Length <= LongestFileName ? name : name[..LongestFileName];
    }
}

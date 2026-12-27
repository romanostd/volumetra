using System.IO.Compression;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Volumetra.Common;

namespace Volumetra.Costs;

public sealed class CostReferences : IDisposable
{
    private static readonly TimeSpan RenewalStep = TimeSpan.FromDays(1);

    private readonly IDbContextFactory<CostsDbContext> _contexts;
    private readonly DatabaseSchema<CostsDbContext> _schema;
    private readonly PublishedReferences _published;
    private readonly SinapiMonths _sinapi;
    private readonly CostOptions _options;
    private readonly TimeProvider _clock;

    private readonly MemoryCache _opened = new(new MemoryCacheOptions { SizeLimit = 3 });

    internal CostReferences(
        IDbContextFactory<CostsDbContext> contexts,
        DatabaseSchema<CostsDbContext> schema,
        PublishedReferences published,
        SinapiMonths sinapi,
        IOptions<CostOptions> options,
        TimeProvider clock) =>
        (_contexts, _schema, _published, _sinapi, _options, _clock) =
        (contexts, schema, published, sinapi, options.Value, clock);

    public void Dispose() => _opened.Dispose();

    public async Task<IReadOnlyList<CostReference>> ListAsync(Guid visitor, CancellationToken cancellation)
    {
        await _schema.EnsureAsync(cancellation);
        await using var context = await _contexts.CreateDbContextAsync(cancellation);
        var uploaded = await Visible(context, visitor)
            .OrderByDescending(reference => reference.CreatedAt)
            .Select(reference => reference.ReferenceId)
            .ToListAsync(cancellation);
        var references = new List<CostReference>();
        foreach (var id in uploaded)
        {
            if (await FindAsync(visitor, id, cancellation) is { } table)
            {
                references.Add(table.Reference);
            }
        }

        return [.. references.Concat(await _sinapi.ListLatestAsync(cancellation)).DistinctBy(reference => reference.Id),
            .. _published.Tables.Select(table => table.Reference)];
    }

    public async Task<PriceTable?> FindAsync(Guid visitor, string id, CancellationToken cancellation) =>
        _published.Find(id)
        ?? await FindSinapiAsync(id, cancellation)
        ?? await FindUploadedAsync(visitor, id, cancellation);

    private async Task<PriceTable?> FindSinapiAsync(string id, CancellationToken cancellation)
    {
        if (_opened.TryGetValue(id, out PriceTable? opened))
        {
            return opened;
        }

        return await _sinapi.FindAsync(id, cancellation) is { } file
            ? _opened.Set(id, new PriceTable(file), new MemoryCacheEntryOptions { Size = 1, SlidingExpiration = TimeSpan.FromMinutes(10) })
            : null;
    }

    private async Task<PriceTable?> FindUploadedAsync(Guid visitor, string id, CancellationToken cancellation)
    {
        await _schema.EnsureAsync(cancellation);
        await using var context = await _contexts.CreateDbContextAsync(cancellation);
        var createdAt = await Visible(context, visitor)
            .Where(reference => reference.ReferenceId == id)
            .Select(reference => (DateTimeOffset?)reference.CreatedAt)
            .SingleOrDefaultAsync(cancellation);
        if (createdAt is null)
        {
            return null;
        }

        return await _opened.GetOrCreateAsync((visitor, id, createdAt), async entry =>
        {
            entry.Size = 1;
            entry.SlidingExpiration = TimeSpan.FromMinutes(10);
            var content = await context.References
                .Where(reference => reference.VisitorId == visitor && reference.ReferenceId == id)
                .Select(reference => reference.Content)
                .SingleAsync(cancellation);
            await using var gzip = new GZipStream(new MemoryStream(content), CompressionMode.Decompress);
            return new PriceTable((await JsonSerializer.DeserializeAsync<ReferenceFile>(
                gzip, JsonSerializerOptions.Web, cancellation))!);
        });
    }

    public async Task KeepAsync(Guid visitor, string id, CancellationToken cancellation)
    {
        var until = _clock.GetUtcNow() + _options.RetentionInUse;
        var renewal = until - RenewalStep;
        await using var context = await _contexts.CreateDbContextAsync(cancellation);
        await Visible(context, visitor)
            .Where(reference => reference.ReferenceId == id && reference.ExpiresAt < renewal)
            .ExecuteUpdateAsync(set => set.SetProperty(reference => reference.ExpiresAt, until), cancellation);
    }

    internal async Task<bool> SaveAsync(Guid visitor, ReferenceFile file, CancellationToken cancellation)
    {
        using var content = new MemoryStream();
        await using (var gzip = new GZipStream(content, CompressionLevel.Optimal, leaveOpen: true))
        {
            await JsonSerializer.SerializeAsync(gzip, file, JsonSerializerOptions.Web, cancellation);
        }

        await DeleteExpiredAsync(cancellation);
        await using var context = await _contexts.CreateDbContextAsync(cancellation);
        var now = _clock.GetUtcNow();
        var id = file.Reference.Id;
        var others = context.References.Where(reference => reference.VisitorId != visitor || reference.ReferenceId != id);
        if (await others.CountAsync(cancellation) >= _options.Total
            || await others.CountAsync(reference => reference.VisitorId == visitor, cancellation) >= _options.PerVisitor)
        {
            return false;
        }

        await context.References
            .Where(reference => reference.VisitorId == visitor && reference.ReferenceId == id)
            .ExecuteDeleteAsync(cancellation);
        context.Add(new UploadedReference(visitor, id, content.ToArray(), now, now + _options.Retention));
        await context.SaveChangesAsync(cancellation);
        return true;
    }

    internal async Task DeleteExpiredAsync(CancellationToken cancellation)
    {
        await _schema.EnsureAsync(cancellation);
        await using var context = await _contexts.CreateDbContextAsync(cancellation);
        var now = _clock.GetUtcNow();
        await context.References.Where(reference => reference.ExpiresAt <= now).ExecuteDeleteAsync(cancellation);
    }

    private IQueryable<UploadedReference> Visible(CostsDbContext context, Guid visitor)
    {
        var now = _clock.GetUtcNow();
        return context.References.AsNoTracking()
            .Where(reference => reference.VisitorId == visitor && reference.ExpiresAt > now);
    }
}

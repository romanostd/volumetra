using System.IO.Compression;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Volumetra.Common;

namespace Volumetra.Costs;

internal sealed class SinapiMonths(
    IDbContextFactory<CostsDbContext> contexts, DatabaseSchema<CostsDbContext> schema, TimeProvider clock) : IDisposable
{
    private const string DefaultState = "SP";

    private readonly MemoryCache _catalogues = new(new MemoryCacheOptions { SizeLimit = 1 });

    public void Dispose() => _catalogues.Dispose();

    public async Task<bool> TryStartCheckAsync(TimeSpan interval, CancellationToken cancellation)
    {
        await schema.EnsureAsync(cancellation);
        await using var context = await contexts.CreateDbContextAsync(cancellation);
        var now = clock.GetUtcNow();
        return await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO costs.sinapi_checks ("Id", "At") VALUES (1, {now})
            ON CONFLICT ("Id") DO UPDATE SET "At" = excluded."At" WHERE sinapi_checks."At" <= {now - interval}
            """,
            cancellation) == 1;
    }

    public async Task<string?> LatestAsync(CancellationToken cancellation)
    {
        await schema.EnsureAsync(cancellation);
        await using var context = await contexts.CreateDbContextAsync(cancellation);
        return await context.SinapiMonths.MaxAsync(month => month.Month, cancellation);
    }

    public async Task<IReadOnlyList<CostReference>> ListLatestAsync(CancellationToken cancellation)
    {
        var latest = await LatestAsync(cancellation);
        await using var context = await contexts.CreateDbContextAsync(cancellation);
        var stored = await context.SinapiPrices
            .Where(prices => prices.Month == latest)
            .Join(
                context.SinapiMonths,
                prices => prices.Month,
                month => month.Month,
                (prices, month) => new { prices.State, prices.Basis, month.Month, month.Issued })
            .ToListAsync(cancellation);
        return [.. stored
            .OrderBy(prices => prices.Basis)
            .ThenBy(prices => prices.State != DefaultState)
            .ThenBy(prices => prices.State, StringComparer.Ordinal)
            .Select(prices => SinapiReference.Describe(prices.State, prices.Month, prices.Basis, prices.Issued))];
    }

    public async Task<ReferenceFile?> FindAsync(string reference, CancellationToken cancellation)
    {
        await schema.EnsureAsync(cancellation);
        await using var context = await contexts.CreateDbContextAsync(cancellation);
        var stored = await context.SinapiPrices.AsNoTracking()
            .SingleOrDefaultAsync(prices => prices.ReferenceId == reference, cancellation);
        return stored is null
            ? null
            : SinapiReference.FileOf(
                await CatalogueAsync(context, stored.Month, cancellation),
                new(stored.State, stored.Basis, await UnpackAsync<List<decimal?>>(stored.Costs, cancellation)));
    }

    public async Task SaveAsync(SinapiMonth month, CancellationToken cancellation)
    {
        await schema.EnsureAsync(cancellation);
        await using var context = await contexts.CreateDbContextAsync(cancellation);
        var name = month.Catalogue.Month;
        context.Add(new StoredSinapiMonth(
            name, month.Catalogue.Issued, await PackAsync(month.Catalogue, cancellation), clock.GetUtcNow()));
        foreach (var prices in month.Prices)
        {
            context.Add(new StoredSinapiPrices(
                SinapiReference.IdOf(prices.State, name, prices.Basis),
                name,
                prices.State,
                prices.Basis,
                await PackAsync(prices.Costs, cancellation)));
        }

        await context.SaveChangesAsync(cancellation);
    }

    private async Task<SinapiCatalogue> CatalogueAsync(
        CostsDbContext context, string month, CancellationToken cancellation) =>
        (await _catalogues.GetOrCreateAsync(month, async entry =>
        {
            entry.Size = 1;
            entry.SlidingExpiration = TimeSpan.FromMinutes(10);
            var content = await context.SinapiMonths
                .Where(stored => stored.Month == month)
                .Select(stored => stored.Catalogue)
                .SingleAsync(cancellation);
            return await UnpackAsync<SinapiCatalogue>(content, cancellation);
        }))!;

    private static async Task<byte[]> PackAsync<T>(T value, CancellationToken cancellation)
    {
        using var content = new MemoryStream();
        await using (var gzip = new GZipStream(content, CompressionLevel.Optimal, leaveOpen: true))
        {
            await JsonSerializer.SerializeAsync(gzip, value, JsonSerializerOptions.Web, cancellation);
        }

        return content.ToArray();
    }

    private static async Task<T> UnpackAsync<T>(byte[] content, CancellationToken cancellation)
    {
        await using var gzip = new GZipStream(new MemoryStream(content), CompressionMode.Decompress);
        return (await JsonSerializer.DeserializeAsync<T>(gzip, JsonSerializerOptions.Web, cancellation))!;
    }
}

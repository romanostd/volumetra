using Microsoft.EntityFrameworkCore;

namespace Volumetra.Common;

public sealed class DatabaseSchema<TContext>(IDbContextFactory<TContext> contexts) : IDisposable
    where TContext : DbContext
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile bool _ready;

    public async Task EnsureAsync(CancellationToken cancellation)
    {
        if (_ready)
        {
            return;
        }

        await _gate.WaitAsync(cancellation);
        try
        {
            if (!_ready)
            {
                await using var context = await contexts.CreateDbContextAsync(cancellation);
                await context.Database.MigrateAsync(cancellation);
                _ready = true;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();
}

using Microsoft.EntityFrameworkCore;

namespace Volumetra.Models;

/// <summary>
/// Atualiza as tabelas na primeira necessidade, e não na subida: a API precisa responder /health/live
/// com o banco fora do ar. Quem chega durante a atualização espera por ela.
/// </summary>
internal sealed class ModelsSchema(IDbContextFactory<ModelsDbContext> contexts) : IDisposable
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

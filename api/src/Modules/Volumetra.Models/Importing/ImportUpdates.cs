using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Volumetra.Models.Importing;

/// <summary>
/// Leva o andamento de quem processa para quem acompanha, pela memória, sem consultar o banco.
/// Basta porque há uma réplica só; quem perder um aviso relê o estado salvo ao reconectar.
/// </summary>
internal sealed class ImportUpdates : IDisposable
{
    private readonly ConcurrentDictionary<Channel<ImportView>, Guid> _followers = new();
    private readonly SemaphoreSlim _work = new(0, 1);

    public void Publish(ImportView view)
    {
        foreach (var (channel, id) in _followers)
        {
            if (id == view.Id)
            {
                channel.Writer.TryWrite(view);
            }
        }
    }

    /// <param name="readSaved">Lido depois da inscrição, para nenhuma mudança cair entre os dois.</param>
    public async IAsyncEnumerable<ImportView> Follow(
        Guid id,
        Func<Task<ImportView?>> readSaved,
        [EnumeratorCancellation] CancellationToken cancellation)
    {
        // Só o aviso mais novo interessa a quem está atrasado.
        var channel = Channel.CreateBounded<ImportView>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest });
        _followers[channel] = id;
        try
        {
            var view = await readSaved();
            while (view is not null)
            {
                yield return view;
                if (view.Status is ImportStatus.Completed or ImportStatus.Failed)
                {
                    yield break;
                }

                view = await channel.Reader.ReadAsync(cancellation);
            }
        }
        finally
        {
            _followers.TryRemove(channel, out _);
        }
    }

    /// <summary>Acorda o processamento. Um aviso pendente vale por todos.</summary>
    public void SignalWork()
    {
        try
        {
            _work.Release();
        }
        catch (SemaphoreFullException)
        {
            return;
        }
    }

    public Task WaitForWork(TimeSpan atMost, CancellationToken cancellation) => _work.WaitAsync(atMost, cancellation);

    public void Dispose() => _work.Dispose();
}

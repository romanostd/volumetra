using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volumetra.Common;
using Volumetra.Costs;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class ExpiredReferencesCleanupTests
{
    [Fact]
    public async Task A_database_failure_during_shutdown_does_not_bring_the_host_down()
    {
        var contexts = new ContextsThatFailWhenStopped();
        var options = Options.Create(new CostOptions());
        using var schema = new DatabaseSchema<CostsDbContext>(contexts);
        using var sinapi = new SinapiMonths(contexts, schema, TimeProvider.System);
        using var references = new CostReferences(
            contexts,
            schema,
            PublishedReferences.Load(PublishedReferences.DefaultDirectory),
            sinapi,
            options,
            TimeProvider.System);
        using var cleanup = new ExpiredReferencesCleanup(
            references, options, TimeProvider.System, NullLogger<ExpiredReferencesCleanup>.Instance);

        await cleanup.StartAsync(TestContext.Current.CancellationToken);
        await contexts.Requested.WaitAsync(TestContext.Current.CancellationToken);
        await cleanup.StopAsync(TestContext.Current.CancellationToken);

        Assert.Equal(TaskStatus.Canceled, cleanup.ExecuteTask!.Status);
    }

    private sealed class ContextsThatFailWhenStopped : IDbContextFactory<CostsDbContext>
    {
        private readonly TaskCompletionSource _requested = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Requested => _requested.Task;

        public CostsDbContext CreateDbContext() => throw new NotSupportedException();

        public async Task<CostsDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        {
            var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await using var registration = cancellationToken.Register(stopped.SetResult);
            _requested.SetResult();
            await stopped.Task;
            throw new InvalidOperationException("Conexão recusada.");
        }
    }
}

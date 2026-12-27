namespace Volumetra.Costs;

internal sealed class CostOptions
{
    public long MaxFileBytes { get; init; } = 25 * 1024 * 1024;

    public int PerVisitor { get; init; } = 3;

    public int Total { get; init; } = 100;

    public TimeSpan Retention { get; init; } = TimeSpan.FromHours(24);

    public TimeSpan CleanupInterval { get; init; } = TimeSpan.FromHours(1);
}

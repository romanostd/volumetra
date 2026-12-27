namespace Volumetra.Costs;

internal sealed class CostOptions
{
    public long MaxFileBytes { get; init; } = 25 * 1024 * 1024;

    public int PerVisitor { get; init; } = 6;

    public int Total { get; init; } = 100;

    public TimeSpan Retention { get; init; } = TimeSpan.FromHours(24);

    public TimeSpan RetentionInUse { get; init; } = TimeSpan.FromDays(90);

    public string SinapiUrl { get; init; } = "";

    public TimeSpan SinapiCheckInterval { get; init; } = TimeSpan.FromHours(6);

    public TimeSpan CleanupInterval { get; init; } = TimeSpan.FromHours(1);
}

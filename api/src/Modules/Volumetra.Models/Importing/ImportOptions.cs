namespace Volumetra.Models.Importing;

internal sealed class ImportOptions
{
    public long MaxFileBytes { get; init; } = 30 * 1024 * 1024;

    public long MaxCompressedBytes { get; init; } = 12 * 1024 * 1024;

    public int PerVisitor { get; init; } = 3;

    public int PerDay { get; init; } = 30;

    public TimeSpan Retention { get; init; } = TimeSpan.FromHours(24);

    public TimeSpan Lease { get; init; } = TimeSpan.FromMinutes(2);
}

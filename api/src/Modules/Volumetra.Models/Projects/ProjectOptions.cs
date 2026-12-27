namespace Volumetra.Models.Projects;

internal sealed class ProjectOptions
{
    public int PerVisitor { get; init; } = 20;

    public TimeSpan Retention { get; init; } = TimeSpan.FromDays(90);
}

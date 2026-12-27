using Volumetra.Models.Importing;

namespace Volumetra.Models.Projects;

public sealed record ProjectView(
    Guid Id,
    string Name,
    IReadOnlyList<ImportView> Models,
    bool CountRepetitions,
    DateTimeOffset ExpiresAt)
{
    internal static ProjectView From(Project project, IReadOnlyList<Import> models) => new(
        project.Id,
        project.Name,
        [.. models.Select(model => ImportView.From(model))],
        project.CountRepetitions,
        project.ExpiresAt);
}

public sealed record ProjectDefinition(string Name, IReadOnlyList<Guid> ModelIds, bool CountRepetitions);

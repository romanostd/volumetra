using Microsoft.EntityFrameworkCore;
using Volumetra.Models.Importing;

namespace Volumetra.Models.Projects;

internal sealed class ProjectStore(ModelsDbContext context, TimeProvider clock)
{
    public async Task<IReadOnlyList<ProjectView>> ListAsync(Guid visitor, CancellationToken cancellation)
    {
        var projects = await Visible(visitor).OrderBy(project => project.Name).ToListAsync(cancellation);
        var imports = await context.VisibleTo(visitor, clock.GetUtcNow())
            .ToDictionaryAsync(import => import.Id, cancellation);
        return
        [
            .. projects
                .Where(project => project.ModelIds.All(imports.ContainsKey))
                .Select(project => ProjectView.From(project, [.. project.ModelIds.Select(id => imports[id])])),
        ];
    }

    public async Task<ProjectView?> FindAsync(Guid id, Guid visitor, CancellationToken cancellation) =>
        await Visible(visitor).SingleOrDefaultAsync(project => project.Id == id, cancellation) is { } project
        && await ModelsAsync(project.ModelIds, visitor, cancellation) is { } models
            ? ProjectView.From(project, models)
            : null;

    public async Task<ProjectSaving> SaveAsync(
        Guid id, Guid visitor, ProjectDefinition definition, int mostPerVisitor, CancellationToken cancellation)
    {
        if (await ModelsAsync(definition.ModelIds, visitor, cancellation) is not { } models)
        {
            return new(ProjectRefusal.UnknownModel);
        }

        var project = await context.Projects.SingleOrDefaultAsync(project => project.Id == id, cancellation);
        if (project is null)
        {
            if (await Visible(visitor).CountAsync(cancellation) >= mostPerVisitor)
            {
                return new(ProjectRefusal.LimitReached);
            }

            project = new Project(id, visitor);
            context.Add(project);
        }
        else if (project.VisitorId != visitor)
        {
            return new(ProjectRefusal.NotFound);
        }

        project.Define(definition.Name.Trim(), models, definition.CountRepetitions);
        await context.SaveChangesAsync(cancellation);
        return new(ProjectView.From(project, models));
    }

    private IQueryable<Project> Visible(Guid visitor)
    {
        var now = clock.GetUtcNow();
        return context.Projects.AsNoTracking().Where(project => project.VisitorId == visitor && project.ExpiresAt > now);
    }

    private async Task<IReadOnlyList<Import>?> ModelsAsync(
        IReadOnlyList<Guid> ids, Guid visitor, CancellationToken cancellation)
    {
        var found = await context.VisibleTo(visitor, clock.GetUtcNow())
            .Where(import => ids.Contains(import.Id))
            .ToDictionaryAsync(import => import.Id, cancellation);
        return ids.All(found.ContainsKey) ? [.. ids.Select(id => found[id])] : null;
    }
}

internal enum ProjectRefusal
{
    NotFound,
    UnknownModel,
    LimitReached,
}

internal sealed record ProjectSaving(ProjectView? Project, ProjectRefusal? Refusal)
{
    public ProjectSaving(ProjectView project)
        : this(project, null)
    {
    }

    public ProjectSaving(ProjectRefusal refusal)
        : this(null, refusal)
    {
    }
}

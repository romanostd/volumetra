using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Volumetra.Models.Importing;

namespace Volumetra.Models.Projects;

internal sealed class ProjectStore(ModelsDbContext context, IOptions<ProjectOptions> options, TimeProvider clock)
{
    private static readonly TimeSpan RenewalStep = TimeSpan.FromDays(1);

    public async Task<IReadOnlyList<ProjectView>> ListAsync(Guid visitor, CancellationToken cancellation)
    {
        var now = clock.GetUtcNow();
        var projects = await Visible(context, visitor, now).OrderBy(project => project.Name).ToListAsync(cancellation);
        var imports = await context.VisibleTo(visitor, now).ToDictionaryAsync(import => import.Id, cancellation);
        return
        [
            .. projects
                .Where(project => project.ModelIds.All(imports.ContainsKey))
                .Select(project => ProjectView.From(project, [.. project.ModelIds.Select(id => imports[id])])),
        ];
    }

    public static async Task<ProjectView?> FindAsync(
        ModelsDbContext context, Guid id, Guid visitor, DateTimeOffset now, CancellationToken cancellation) =>
        await Visible(context, visitor, now).SingleOrDefaultAsync(project => project.Id == id, cancellation) is { } project
        && await ModelsAsync(context, project.ModelIds, visitor, now, cancellation) is { } models
            ? ProjectView.From(project, models)
            : null;

    public async Task<ProjectView?> OpenAsync(Guid id, Guid visitor, CancellationToken cancellation)
    {
        var now = clock.GetUtcNow();
        var until = now + options.Value.Retention;
        var found = await FindAsync(context, id, visitor, now, cancellation);
        if (found is null || found.ExpiresAt > until - RenewalStep)
        {
            return found;
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellation);
        await context.LockVisitorAsync(visitor, cancellation);
        await KeepAsync([.. found.Models.Select(model => model.Id)], until, cancellation);
        await context.Projects
            .Where(project => project.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(project => project.ExpiresAt, until), cancellation);
        await transaction.CommitAsync(cancellation);
        return found with { ExpiresAt = until };
    }

    public async Task<ProjectSaving> SaveAsync(
        Guid id, Guid visitor, ProjectDefinition definition, CancellationToken cancellation)
    {
        var now = clock.GetUtcNow();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellation);
        await context.LockVisitorAsync(visitor, cancellation);
        if (await ModelsAsync(context, definition.ModelIds, visitor, now, cancellation) is not { } models)
        {
            return new(ProjectRefusal.UnknownModel);
        }

        var project = await context.Projects.SingleOrDefaultAsync(project => project.Id == id, cancellation);
        if (project is null)
        {
            if (await Visible(context, visitor, now).CountAsync(cancellation) >= options.Value.PerVisitor)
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

        var until = now + options.Value.Retention;
        var left = project.ModelIds.Except(definition.ModelIds).ToList();
        project.Define(definition.Name.Trim(), models, definition.CountRepetitions, until);
        await context.SaveChangesAsync(cancellation);
        await KeepAsync(definition.ModelIds, until, cancellation);
        await DeleteUnusedAsync(left, visitor, cancellation);
        await transaction.CommitAsync(cancellation);
        return new(ProjectView.From(project, models));
    }

    public async Task DeleteAsync(Guid id, Guid visitor, CancellationToken cancellation)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellation);
        await context.LockVisitorAsync(visitor, cancellation);
        var project = await context.Projects.SingleOrDefaultAsync(
            project => project.Id == id && project.VisitorId == visitor, cancellation);
        if (project is null)
        {
            return;
        }

        context.Remove(project);
        await context.SaveChangesAsync(cancellation);
        await DeleteUnusedAsync(project.ModelIds, visitor, cancellation);
        await transaction.CommitAsync(cancellation);
    }

    private static IQueryable<Project> Visible(ModelsDbContext context, Guid visitor, DateTimeOffset now) =>
        context.Projects.AsNoTracking().Where(project => project.VisitorId == visitor && project.ExpiresAt > now);

    private static async Task<IReadOnlyList<Import>?> ModelsAsync(
        ModelsDbContext context, IReadOnlyList<Guid> ids, Guid visitor, DateTimeOffset now, CancellationToken cancellation)
    {
        var found = await context.VisibleTo(visitor, now)
            .Where(import => ids.Contains(import.Id))
            .ToDictionaryAsync(import => import.Id, cancellation);
        return ids.All(found.ContainsKey) ? [.. ids.Select(id => found[id])] : null;
    }

    private Task<int> KeepAsync(IReadOnlyList<Guid> models, DateTimeOffset until, CancellationToken cancellation) =>
        context.Imports
            .Where(import => models.Contains(import.Id) && import.ExpiresAt < until)
            .ExecuteUpdateAsync(set => set.SetProperty(import => import.ExpiresAt, until), cancellation);

    private Task<int> DeleteUnusedAsync(IReadOnlyList<Guid> models, Guid visitor, CancellationToken cancellation) =>
        context.Imports
            .Where(import => models.Contains(import.Id))
            .Where(import => !context.Projects.Any(
                project => project.VisitorId == visitor && project.ModelIds.Contains(import.Id)))
            .ExecuteDeleteAsync(cancellation);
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

using Microsoft.EntityFrameworkCore;
using Npgsql;
using Volumetra.Common;

namespace Volumetra.Budgets;

internal sealed class BudgetStore(BudgetsDbContext context, DatabaseSchema<BudgetsDbContext> schema)
{
    public async Task<string?> ReferenceAsync(Guid project, CancellationToken cancellation)
    {
        await schema.EnsureAsync(cancellation);
        return await Of(project).Select(budget => budget.Reference).SingleOrDefaultAsync(cancellation);
    }

    public async Task<IReadOnlyList<BudgetChoice>> ChoicesAsync(Guid project, CancellationToken cancellation) =>
        await Of(project)
            .Join(context.Items, budget => budget.Id, item => item.BudgetId, (_, item) => item)
            .OrderBy(item => item.Order)
            .Select(item => new BudgetChoice(item.Model, item.Line, item.Composition, item.Measure, item.Factor))
            .ToListAsync(cancellation);

    public async Task<bool> SetReferenceAsync(Guid project, string reference, CancellationToken cancellation) =>
        await CreateAsync(project, reference, cancellation) is not null
        && await Of(project).ExecuteUpdateAsync(
            set => set.SetProperty(budget => budget.Reference, reference), cancellation) == 1;

    public async Task<bool> SetItemAsync(
        Guid project, string reference, BudgetChoice choice, CancellationToken cancellation) =>
        await CreateAsync(project, reference, cancellation) is { } budget
        && await UnlessProjectIsGone(() => context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO budgets.items ("BudgetId", "Model", "Line", "Composition", "Measure", "Factor")
            VALUES ({budget}, {choice.Model}, {choice.Line}, {choice.Composition}, {choice.Measure}, {choice.Factor})
            ON CONFLICT ("BudgetId", "Model", "Line", "Composition")
            DO UPDATE SET "Measure" = excluded."Measure", "Factor" = excluded."Factor"
            """,
            cancellation));

    public async Task RemoveItemAsync(
        Guid project, string model, string line, string composition, CancellationToken cancellation)
    {
        await schema.EnsureAsync(cancellation);
        await context.Items
            .Where(item => Of(project).Any(budget => budget.Id == item.BudgetId))
            .Where(item => item.Model == model && item.Line == line && item.Composition == composition)
            .ExecuteDeleteAsync(cancellation);
    }

    private async Task<Guid?> CreateAsync(Guid project, string reference, CancellationToken cancellation)
    {
        await schema.EnsureAsync(cancellation);
        var projectExists = await UnlessProjectIsGone(() => context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO budgets.budgets ("Id", "ProjectId", "Reference")
            VALUES ({Guid.CreateVersion7()}, {project}, {reference})
            ON CONFLICT DO NOTHING
            """,
            cancellation));
        return projectExists
            ? await Of(project).Select(budget => (Guid?)budget.Id).SingleOrDefaultAsync(cancellation)
            : null;
    }

    private IQueryable<SavedBudget> Of(Guid project) =>
        context.Budgets.AsNoTracking().Where(budget => budget.ProjectId == project);

    private static async Task<bool> UnlessProjectIsGone(Func<Task> write)
    {
        try
        {
            await write();
            return true;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return false;
        }
    }
}

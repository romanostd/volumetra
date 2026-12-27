using Microsoft.EntityFrameworkCore;
using Npgsql;
using Volumetra.Common;

namespace Volumetra.Budgets;

internal sealed class BudgetStore(BudgetsDbContext context, DatabaseSchema<BudgetsDbContext> schema)
{
    public async Task<string?> ReferenceAsync(BudgetOwner owner, CancellationToken cancellation)
    {
        await schema.EnsureAsync(cancellation);
        return await Of(owner).Select(budget => budget.Reference).SingleOrDefaultAsync(cancellation);
    }

    public async Task<IReadOnlyList<BudgetChoice>> ChoicesAsync(BudgetOwner owner, CancellationToken cancellation) =>
        await Of(owner)
            .Join(context.Items, budget => budget.Id, item => item.BudgetId, (_, item) => item)
            .OrderBy(item => item.Order)
            .Select(item => new BudgetChoice(item.Model, item.Line, item.Composition, item.Measure, item.Factor))
            .ToListAsync(cancellation);

    public async Task<bool> SetReferenceAsync(BudgetOwner owner, string reference, CancellationToken cancellation) =>
        await CreateAsync(owner, reference, cancellation) is not null
        && await Of(owner).ExecuteUpdateAsync(
            set => set.SetProperty(budget => budget.Reference, reference), cancellation) == 1;

    public async Task<bool> SetItemAsync(
        BudgetOwner owner, string reference, BudgetChoice choice, CancellationToken cancellation) =>
        await CreateAsync(owner, reference, cancellation) is { } budget
        && await UnlessOwnerIsGone(() => context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO budgets.items ("BudgetId", "Model", "Line", "Composition", "Measure", "Factor")
            VALUES ({budget}, {choice.Model}, {choice.Line}, {choice.Composition}, {choice.Measure}, {choice.Factor})
            ON CONFLICT ("BudgetId", "Model", "Line", "Composition")
            DO UPDATE SET "Measure" = excluded."Measure", "Factor" = excluded."Factor"
            """,
            cancellation));

    public async Task RemoveItemAsync(
        BudgetOwner owner, string model, string line, string composition, CancellationToken cancellation)
    {
        await schema.EnsureAsync(cancellation);
        await context.Items
            .Where(item => Of(owner).Any(budget => budget.Id == item.BudgetId))
            .Where(item => item.Model == model && item.Line == line && item.Composition == composition)
            .ExecuteDeleteAsync(cancellation);
    }

    private async Task<Guid?> CreateAsync(BudgetOwner owner, string reference, CancellationToken cancellation)
    {
        await schema.EnsureAsync(cancellation);
        Guid? import = owner.Kind == OwnerKind.Import ? owner.Id : null;
        Guid? project = owner.Kind == OwnerKind.Project ? owner.Id : null;
        var ownerExists = await UnlessOwnerIsGone(() => context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO budgets.budgets ("Id", "ImportId", "ProjectId", "Reference")
            VALUES ({Guid.CreateVersion7()}, {import}, {project}, {reference})
            ON CONFLICT DO NOTHING
            """,
            cancellation));
        return ownerExists
            ? await Of(owner).Select(budget => (Guid?)budget.Id).SingleOrDefaultAsync(cancellation)
            : null;
    }

    private IQueryable<SavedBudget> Of(BudgetOwner owner) => owner.Kind == OwnerKind.Import
        ? context.Budgets.AsNoTracking().Where(budget => budget.ImportId == owner.Id)
        : context.Budgets.AsNoTracking().Where(budget => budget.ProjectId == owner.Id);

    private static async Task<bool> UnlessOwnerIsGone(Func<Task> write)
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

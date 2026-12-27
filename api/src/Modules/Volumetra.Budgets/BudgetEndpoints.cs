using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Volumetra.Common;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;

namespace Volumetra.Budgets;

public sealed record ReferenceChoice(string Reference);

internal static class BudgetEndpoints
{
    private const decimal LargestFactor = 100;

    public static void Map(IEndpointRouteBuilder routes)
    {
        var budget = routes.MapGroup("/api/imports/{id:guid}/budget")
            .WithTags("Budgets")
            .ProducesProblem(StatusCodes.Status404NotFound);
        budget.MapGet("/", Get).WithName("GetBudget");
        budget.MapPut("/reference", SetReference)
            .WithName("SetBudgetReference")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        budget.MapPut("/items", SetItem)
            .WithName("SetBudgetItem")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        budget.MapDelete("/items", RemoveItem).WithName("RemoveBudgetItem");
    }

    private static async Task<Results<Ok<Budget>, ProblemHttpResult>> Get(
        Guid id,
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        ImportedModels models,
        CostReferences references,
        DatabaseSchema<BudgetsDbContext> schema,
        BudgetsDbContext context,
        CancellationToken cancellation) =>
        await FindTakeoff(models, schema, id, visitor, cancellation) is { } takeoff
            ? TypedResults.Ok(await Calculate(context, references, id, visitor, takeoff, cancellation))
            : ImportedModels.NotFound();

    private static async Task<Results<Ok<Budget>, ProblemHttpResult>> SetReference(
        Guid id,
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        ReferenceChoice choice,
        ImportedModels models,
        CostReferences references,
        DatabaseSchema<BudgetsDbContext> schema,
        BudgetsDbContext context,
        CancellationToken cancellation)
    {
        if (await FindTakeoff(models, schema, id, visitor, cancellation) is not { } takeoff)
        {
            return ImportedModels.NotFound();
        }

        if (await references.FindAsync(visitor, choice.Reference, cancellation) is null)
        {
            return Refuse("unknown-reference", "Referência de preços não encontrada");
        }

        await references.KeepAsync(visitor, choice.Reference, cancellation);
        return await Save(() => context.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO budgets.budgets ("ImportId", "Reference") VALUES ({id}, {choice.Reference})
                ON CONFLICT ("ImportId") DO UPDATE SET "Reference" = excluded."Reference"
                """,
                cancellation))
            ? TypedResults.Ok(await Calculate(context, references, id, visitor, takeoff, cancellation))
            : ImportedModels.NotFound();
    }

    private static async Task<Results<Ok<Budget>, ProblemHttpResult>> SetItem(
        Guid id,
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        BudgetChoice choice,
        ImportedModels models,
        CostReferences references,
        DatabaseSchema<BudgetsDbContext> schema,
        BudgetsDbContext context,
        CancellationToken cancellation)
    {
        if (await FindTakeoff(models, schema, id, visitor, cancellation) is not { } takeoff)
        {
            return ImportedModels.NotFound();
        }

        var prices = await PricesOf(context, references, id, visitor, cancellation);
        if (prices.Find(choice.Composition) is not { } composition)
        {
            return Refuse("unknown-composition", "A composição não existe nesta referência de preços");
        }

        if (takeoff.Lines.FirstOrDefault(line => line.ElementIds[0] == choice.Line) is not { } line)
        {
            return Refuse("unknown-line", "A linha não existe neste modelo");
        }

        if (!BudgetCalculator.MeasuresFor(line, composition.Unit).Contains(choice.Measure))
        {
            return Refuse("wrong-measure", $"A linha não tem {choice.Measure} em {composition.Unit}");
        }

        if (choice.Factor is <= 0 or > LargestFactor)
        {
            return Refuse("wrong-factor", $"O fator deve ser maior que 0 e no máximo {LargestFactor}");
        }

        await references.KeepAsync(visitor, prices.Reference.Id, cancellation);
        return await Save(() => context.Database.ExecuteSqlAsync(
                $"""
                WITH budget AS (
                    INSERT INTO budgets.budgets ("ImportId", "Reference") VALUES ({id}, {prices.Reference.Id})
                    ON CONFLICT ("ImportId") DO NOTHING)
                INSERT INTO budgets.items ("ImportId", "Line", "Composition", "Measure", "Factor")
                VALUES ({id}, {choice.Line}, {choice.Composition}, {choice.Measure}, {choice.Factor})
                ON CONFLICT ("ImportId", "Line", "Composition")
                DO UPDATE SET "Measure" = excluded."Measure", "Factor" = excluded."Factor"
                """,
                cancellation))
            ? TypedResults.Ok(await Calculate(context, references, id, visitor, takeoff, cancellation))
            : ImportedModels.NotFound();
    }

    private static async Task<Results<Ok<Budget>, ProblemHttpResult>> RemoveItem(
        Guid id,
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        string line,
        string composition,
        ImportedModels models,
        CostReferences references,
        DatabaseSchema<BudgetsDbContext> schema,
        BudgetsDbContext context,
        CancellationToken cancellation)
    {
        if (await FindTakeoff(models, schema, id, visitor, cancellation) is not { } takeoff)
        {
            return ImportedModels.NotFound();
        }

        await context.Items
            .Where(item => item.ImportId == id && item.Line == line && item.Composition == composition)
            .ExecuteDeleteAsync(cancellation);
        return TypedResults.Ok(await Calculate(context, references, id, visitor, takeoff, cancellation));
    }

    private static async Task<ModelTakeoff?> FindTakeoff(
        ImportedModels models, DatabaseSchema<BudgetsDbContext> schema, Guid id, Guid visitor, CancellationToken cancellation)
    {
        if (await models.ElementsAsync(id, visitor, cancellation) is not { } elements)
        {
            return null;
        }

        await schema.EnsureAsync(cancellation);
        return TakeoffCalculator.Calculate(elements);
    }

    private static async Task<Budget> Calculate(
        BudgetsDbContext context,
        CostReferences references,
        Guid id,
        Guid visitor,
        ModelTakeoff takeoff,
        CancellationToken cancellation)
    {
        var prices = await PricesOf(context, references, id, visitor, cancellation);
        var items = await context.Items.AsNoTracking()
            .Where(item => item.ImportId == id)
            .OrderBy(item => item.Order)
            .ToListAsync(cancellation);
        return BudgetCalculator.Calculate(
            takeoff,
            prices,
            items.Select(item => new BudgetChoice(item.Line, item.Composition, item.Measure, item.Factor)));
    }

    private static async Task<PriceTable> PricesOf(
        BudgetsDbContext context, CostReferences references, Guid id, Guid visitor, CancellationToken cancellation)
    {
        var chosen = await context.Budgets
            .Where(budget => budget.ImportId == id)
            .Select(budget => budget.Reference)
            .SingleOrDefaultAsync(cancellation)
            ?? (await references.ListAsync(visitor, cancellation))[0].Id;
        return await references.FindAsync(visitor, chosen, cancellation)
            ?? throw new InvalidOperationException($"A referência {chosen} de um orçamento deixou de existir.");
    }

    private static async Task<bool> Save(Func<Task<int>> write)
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

    private static ProblemHttpResult Refuse(string code, string title) => TypedResults.Problem(
        statusCode: StatusCodes.Status422UnprocessableEntity,
        title: title,
        extensions: new Dictionary<string, object?> { ["code"] = code });
}

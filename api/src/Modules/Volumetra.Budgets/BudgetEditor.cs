using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;

namespace Volumetra.Budgets;

internal sealed class BudgetEditor(ImportedModels models, CostReferences references, BudgetStore store)
{
    private const decimal LargestFactor = 100;

    public async Task<Results<Ok<Budget>, ProblemHttpResult>> GetAsync(
        BudgetOwner owner, Guid visitor, CancellationToken cancellation) =>
        await FindTakeoffs(owner, visitor, cancellation) is { } takeoffs
            ? await Calculate(owner, visitor, takeoffs, cancellation)
            : NotFound(owner);

    public async Task<Results<Ok<Budget>, ProblemHttpResult>> SetReferenceAsync(
        BudgetOwner owner, Guid visitor, string reference, CancellationToken cancellation)
    {
        if (await FindTakeoffs(owner, visitor, cancellation) is not { } takeoffs)
        {
            return NotFound(owner);
        }

        if (await references.FindAsync(visitor, reference, cancellation) is null)
        {
            return Refuse("unknown-reference", "Referência de preços não encontrada");
        }

        await references.KeepAsync(visitor, reference, cancellation);
        return await store.SetReferenceAsync(owner, reference, cancellation)
            ? await Calculate(owner, visitor, takeoffs, cancellation)
            : NotFound(owner);
    }

    public async Task<Results<Ok<Budget>, ProblemHttpResult>> SetItemAsync(
        BudgetOwner owner, Guid visitor, BudgetChoice choice, CancellationToken cancellation)
    {
        if (await FindTakeoffs(owner, visitor, cancellation) is not { } takeoffs)
        {
            return NotFound(owner);
        }

        var prices = await PricesOf(owner, visitor, cancellation);
        if (Refusal(choice, takeoffs, prices) is { } refusal)
        {
            return refusal;
        }

        await references.KeepAsync(visitor, prices.Reference.Id, cancellation);
        return await store.SetItemAsync(owner, prices.Reference.Id, choice, cancellation)
            ? await Calculate(owner, visitor, takeoffs, cancellation)
            : NotFound(owner);
    }

    public async Task<Results<Ok<Budget>, ProblemHttpResult>> RemoveItemAsync(
        BudgetOwner owner, Guid visitor, string model, string line, string composition, CancellationToken cancellation)
    {
        if (await FindTakeoffs(owner, visitor, cancellation) is not { } takeoffs)
        {
            return NotFound(owner);
        }

        await store.RemoveItemAsync(owner, model, line, composition, cancellation);
        return await Calculate(owner, visitor, takeoffs, cancellation);
    }

    private static ProblemHttpResult? Refusal(
        BudgetChoice choice, IReadOnlyList<ModelTakeoffEntry> takeoffs, PriceTable prices)
    {
        if (prices.Find(choice.Composition) is not { } composition)
        {
            return Refuse("unknown-composition", "A composição não existe nesta referência de preços");
        }

        var line = takeoffs
            .FirstOrDefault(model => model.ModelId == choice.Model)?
            .Takeoff.Lines.FirstOrDefault(line => line.Id == choice.Line);
        if (line is null)
        {
            return Refuse("unknown-line", "A linha não existe neste modelo");
        }

        if (!BudgetCalculator.MeasuresFor(line, composition.Unit).Contains(choice.Measure))
        {
            return Refuse("wrong-measure", $"A linha não tem {choice.Measure} em {composition.Unit}");
        }

        return choice.Factor is <= 0 or > LargestFactor
            ? Refuse("wrong-factor", $"O fator deve ser maior que 0 e no máximo {LargestFactor}")
            : null;
    }

    private async Task<IReadOnlyList<ModelTakeoffEntry>?> FindTakeoffs(
        BudgetOwner owner, Guid visitor, CancellationToken cancellation)
    {
        if (owner.Kind == OwnerKind.Import)
        {
            return await models.ElementsAsync(owner.Id, visitor, cancellation) is { } elements
                ? [new(owner.Id.ToString(), "", TakeoffCalculator.Calculate(elements))]
                : null;
        }

        return await models.ProjectAsync(owner.Id, visitor, cancellation) is { } project
            ? ProjectTakeoffCalculator.Calculate(project.Models, project.CountRepetitions).Models
            : null;
    }

    private async Task<Ok<Budget>> Calculate(
        BudgetOwner owner, Guid visitor, IReadOnlyList<ModelTakeoffEntry> takeoffs, CancellationToken cancellation) =>
        TypedResults.Ok(BudgetCalculator.Calculate(
            takeoffs,
            await PricesOf(owner, visitor, cancellation),
            await store.ChoicesAsync(owner, cancellation)));

    private async Task<PriceTable> PricesOf(BudgetOwner owner, Guid visitor, CancellationToken cancellation)
    {
        var chosen = await store.ReferenceAsync(owner, cancellation)
            ?? (await references.ListAsync(visitor, cancellation))[0].Id;
        return await references.FindAsync(visitor, chosen, cancellation)
            ?? throw new InvalidOperationException($"A referência {chosen} de um orçamento deixou de existir.");
    }

    private static ProblemHttpResult NotFound(BudgetOwner owner) =>
        owner.Kind == OwnerKind.Import ? ImportedModels.NotFound() : ImportedModels.ProjectNotFound();

    private static ProblemHttpResult Refuse(string code, string title) => TypedResults.Problem(
        statusCode: StatusCodes.Status422UnprocessableEntity,
        title: title,
        extensions: new Dictionary<string, object?> { ["code"] = code });
}

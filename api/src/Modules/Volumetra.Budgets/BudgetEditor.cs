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
        Guid project, Guid visitor, CancellationToken cancellation) =>
        await FindTakeoffs(project, visitor, cancellation) is { } takeoffs
            ? await Calculate(project, visitor, takeoffs, cancellation)
            : ImportedModels.ProjectNotFound();

    public async Task<Results<Ok<Budget>, ProblemHttpResult>> SetReferenceAsync(
        Guid project, Guid visitor, string reference, CancellationToken cancellation)
    {
        if (await FindTakeoffs(project, visitor, cancellation) is not { } takeoffs)
        {
            return ImportedModels.ProjectNotFound();
        }

        if (await references.FindAsync(visitor, reference, cancellation) is null)
        {
            return Refuse("unknown-reference", "Referência de preços não encontrada");
        }

        return await store.SetReferenceAsync(project, reference, cancellation)
            ? await Calculate(project, visitor, takeoffs, cancellation)
            : ImportedModels.ProjectNotFound();
    }

    public async Task<Results<Ok<Budget>, ProblemHttpResult>> SetItemAsync(
        Guid project, Guid visitor, BudgetChoice choice, CancellationToken cancellation)
    {
        if (await FindTakeoffs(project, visitor, cancellation) is not { } takeoffs)
        {
            return ImportedModels.ProjectNotFound();
        }

        if (await PricesOf(project, visitor, cancellation) is not { } prices)
        {
            return PricesGone();
        }

        if (Refusal(choice, takeoffs, prices) is { } refusal)
        {
            return refusal;
        }

        return await store.SetItemAsync(project, prices.Reference.Id, choice, cancellation)
            ? await Calculate(project, visitor, takeoffs, cancellation)
            : ImportedModels.ProjectNotFound();
    }

    public async Task<Results<Ok<Budget>, ProblemHttpResult>> RemoveItemAsync(
        Guid project, Guid visitor, string model, string line, string composition, CancellationToken cancellation)
    {
        if (await FindTakeoffs(project, visitor, cancellation) is not { } takeoffs)
        {
            return ImportedModels.ProjectNotFound();
        }

        if (await PricesOf(project, visitor, cancellation) is not { } prices)
        {
            return PricesGone();
        }

        var isSuggestion = CompositionSuggester.Suggest(takeoffs, prices)
            .Any(suggestion => suggestion.Key == (model, line, composition));
        return await store.RemoveItemAsync(
            project, prices.Reference.Id, (model, line, composition), isSuggestion, cancellation)
            ? await Calculate(project, visitor, takeoffs, cancellation)
            : ImportedModels.ProjectNotFound();
    }

    public async Task<Results<Ok<Budget>, ProblemHttpResult>> ConfirmSuggestionsAsync(
        Guid project, Guid visitor, CancellationToken cancellation)
    {
        if (await FindTakeoffs(project, visitor, cancellation) is not { } takeoffs)
        {
            return ImportedModels.ProjectNotFound();
        }

        if (await PricesOf(project, visitor, cancellation) is not { } prices)
        {
            return PricesGone();
        }

        var choices = await store.ChoicesAsync(project, cancellation);
        var suggestions = await PendingAsync(project, takeoffs, prices, choices, cancellation);
        return await store.AddItemsAsync(
            project, prices.Reference.Id, [.. suggestions.Select(suggestion => suggestion.Choice)], cancellation)
            ? await Calculate(project, visitor, takeoffs, cancellation)
            : ImportedModels.ProjectNotFound();
    }

    private async Task<IReadOnlyList<Suggestion>> PendingAsync(
        Guid project,
        IReadOnlyList<ModelTakeoffEntry> takeoffs,
        PriceTable prices,
        IReadOnlyList<BudgetChoice> choices,
        CancellationToken cancellation)
    {
        var answered = (await store.DismissalsAsync(project, cancellation))
            .Concat(choices.Select(choice => (choice.Model, choice.Line, choice.Composition)))
            .ToHashSet();
        return [.. CompositionSuggester.Suggest(takeoffs, prices).Where(suggestion => !answered.Contains(suggestion.Key))];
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
        Guid project, Guid visitor, CancellationToken cancellation)
    {
        return await models.ProjectAsync(project, visitor, cancellation) is { } found
            ? ProjectTakeoffCalculator.Calculate(found.Models, found.CountRepetitions).Models
            : null;
    }

    private async Task<Results<Ok<Budget>, ProblemHttpResult>> Calculate(
        Guid project, Guid visitor, IReadOnlyList<ModelTakeoffEntry> takeoffs, CancellationToken cancellation)
    {
        if (await PricesOf(project, visitor, cancellation) is not { } prices)
        {
            return PricesGone();
        }

        await references.KeepAsync(visitor, prices.Reference.Id, cancellation);
        var choices = await store.ChoicesAsync(project, cancellation);
        var suggestions = await PendingAsync(project, takeoffs, prices, choices, cancellation);
        return TypedResults.Ok(BudgetCalculator.Calculate(takeoffs, prices, choices, suggestions));
    }

    private async Task<PriceTable?> PricesOf(Guid project, Guid visitor, CancellationToken cancellation)
    {
        var chosen = await store.ReferenceAsync(project, cancellation)
            ?? (await references.ListAsync(visitor, cancellation))[0].Id;
        return await references.FindAsync(visitor, chosen, cancellation);
    }

    private static ProblemHttpResult PricesGone() => TypedResults.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "A tabela de preços deste orçamento não está mais guardada",
        extensions: new Dictionary<string, object?> { ["code"] = "prices-gone" });

    private static ProblemHttpResult Refuse(string code, string title) => TypedResults.Problem(
        statusCode: StatusCodes.Status422UnprocessableEntity,
        title: title,
        extensions: new Dictionary<string, object?> { ["code"] = code });
}

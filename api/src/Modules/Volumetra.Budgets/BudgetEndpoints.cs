using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Volumetra.Common;

namespace Volumetra.Budgets;

public sealed record ReferenceChoice(string Reference);

internal static class BudgetEndpoints
{
    public static void Map(IEndpointRouteBuilder routes)
    {
        var budget = routes.MapGroup("/api/projects/{id:guid}/budget")
            .WithTags("Budgets")
            .ProducesProblem(StatusCodes.Status404NotFound);
        budget.MapGet("/", (
                Guid id,
                [FromHeader(Name = Visitor.Header)] Guid visitor,
                BudgetEditor editor,
                CancellationToken cancellation) =>
                editor.GetAsync(id, visitor, cancellation))
            .WithName("GetProjectBudget");
        budget.MapPut("/reference", (
                Guid id,
                [FromHeader(Name = Visitor.Header)] Guid visitor,
                ReferenceChoice choice,
                BudgetEditor editor,
                CancellationToken cancellation) =>
                editor.SetReferenceAsync(id, visitor, choice.Reference, cancellation))
            .WithName("SetProjectBudgetReference")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        budget.MapPut("/items", (
                Guid id,
                [FromHeader(Name = Visitor.Header)] Guid visitor,
                BudgetChoice choice,
                BudgetEditor editor,
                CancellationToken cancellation) =>
                editor.SetItemAsync(id, visitor, choice, cancellation))
            .WithName("SetProjectBudgetItem")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        budget.MapDelete("/items", (
                Guid id,
                [FromHeader(Name = Visitor.Header)] Guid visitor,
                string model,
                string line,
                string composition,
                BudgetEditor editor,
                CancellationToken cancellation) =>
                editor.RemoveItemAsync(id, visitor, model, line, composition, cancellation))
            .WithName("RemoveProjectBudgetItem");
        budget.MapPost("/suggestions/confirmation", (
                Guid id,
                [FromHeader(Name = Visitor.Header)] Guid visitor,
                BudgetEditor editor,
                CancellationToken cancellation) =>
                editor.ConfirmSuggestionsAsync(id, visitor, cancellation))
            .WithName("ConfirmProjectBudgetSuggestions");
    }
}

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
        Map(routes, "/api/imports", OwnerKind.Import, "");
        Map(routes, "/api/projects", OwnerKind.Project, "Project");
    }

    private static void Map(IEndpointRouteBuilder routes, string owners, OwnerKind kind, string name)
    {
        var budget = routes.MapGroup($"{owners}/{{id:guid}}/budget")
            .WithTags("Budgets")
            .ProducesProblem(StatusCodes.Status404NotFound);
        budget.MapGet("/", (
                Guid id,
                [FromHeader(Name = Visitor.Header)] Guid visitor,
                BudgetEditor editor,
                CancellationToken cancellation) =>
                editor.GetAsync(new(kind, id), visitor, cancellation))
            .WithName($"Get{name}Budget");
        budget.MapPut("/reference", (
                Guid id,
                [FromHeader(Name = Visitor.Header)] Guid visitor,
                ReferenceChoice choice,
                BudgetEditor editor,
                CancellationToken cancellation) =>
                editor.SetReferenceAsync(new(kind, id), visitor, choice.Reference, cancellation))
            .WithName($"Set{name}BudgetReference")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        budget.MapPut("/items", (
                Guid id,
                [FromHeader(Name = Visitor.Header)] Guid visitor,
                BudgetChoice choice,
                BudgetEditor editor,
                CancellationToken cancellation) =>
                editor.SetItemAsync(new(kind, id), visitor, choice, cancellation))
            .WithName($"Set{name}BudgetItem")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        budget.MapDelete("/items", (
                Guid id,
                [FromHeader(Name = Visitor.Header)] Guid visitor,
                string model,
                string line,
                string composition,
                BudgetEditor editor,
                CancellationToken cancellation) =>
                editor.RemoveItemAsync(new(kind, id), visitor, model, line, composition, cancellation))
            .WithName($"Remove{name}BudgetItem");
    }
}

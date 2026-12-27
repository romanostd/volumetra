using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Volumetra.Common;

namespace Volumetra.Models.Projects;

internal static class ProjectEndpoints
{
    public static void Map(IEndpointRouteBuilder routes)
    {
        var projects = routes.MapGroup("/api/projects").WithTags("Projects");
        projects.AddEndpointFilter<SchemaFilter>();

        projects.MapGet("/", List).WithName("ListProjects");

        projects.MapGet("/{id:guid}", Get)
            .WithName("GetProject")
            .ProducesProblem(StatusCodes.Status404NotFound);

        projects.MapPut("/{id:guid}", Put)
            .WithName("PutProject")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesValidationProblem();

        projects.MapDelete("/{id:guid}", Delete).WithName("DeleteProject");
    }

    private static Task<IReadOnlyList<ProjectView>> List(
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        ProjectStore store,
        CancellationToken cancellation) =>
        store.ListAsync(visitor, cancellation);

    private static async Task<Results<Ok<ProjectView>, ProblemHttpResult>> Get(
        Guid id,
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        ProjectStore store,
        CancellationToken cancellation) =>
        await store.OpenAsync(id, visitor, cancellation) is { } project
            ? TypedResults.Ok(project)
            : ImportedModels.ProjectNotFound();

    private static async Task<Results<Ok<ProjectView>, ProblemHttpResult, ValidationProblem>> Put(
        Guid id,
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        ProjectDefinition definition,
        ProjectStore store,
        CancellationToken cancellation)
    {
        var errors = Validate(definition);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var saving = await store.SaveAsync(id, visitor, definition, cancellation);
        return saving.Refusal switch
        {
            null => TypedResults.Ok(saving.Project),
            ProjectRefusal.NotFound => ImportedModels.ProjectNotFound(),
            ProjectRefusal.UnknownModel => ImportedModels.NotFound(),
            ProjectRefusal.LimitReached => TypedResults.Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                title: "O limite de projetos foi atingido",
                extensions: new Dictionary<string, object?> { ["code"] = "project-limit" }),
            _ => throw new InvalidOperationException($"{saving.Refusal}"),
        };
    }

    private static async Task<NoContent> Delete(
        Guid id,
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        ProjectStore store,
        CancellationToken cancellation)
    {
        await store.DeleteAsync(id, visitor, cancellation);
        return TypedResults.NoContent();
    }

    private static Dictionary<string, string[]> Validate(ProjectDefinition definition)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(definition.Name) || definition.Name.Trim().Length > Project.MaxNameLength)
        {
            errors["name"] = [$"Informe um nome de até {Project.MaxNameLength} caracteres."];
        }

        if (definition.ModelIds is not { Count: <= Project.MaxModels })
        {
            errors["modelIds"] = [$"Escolha até {Project.MaxModels} modelos."];
        }
        else if (definition.ModelIds.Distinct().Count() != definition.ModelIds.Count)
        {
            errors["modelIds"] = ["Cada modelo só pode entrar uma vez."];
        }

        return errors;
    }
}

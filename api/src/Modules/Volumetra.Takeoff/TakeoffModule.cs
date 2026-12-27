using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Volumetra.Common;
using Volumetra.Models;

namespace Volumetra.Takeoff;

public static class TakeoffModule
{
    public static IServiceCollection AddTakeoffModule(this IServiceCollection services) => services;

    public static IEndpointRouteBuilder MapTakeoffModule(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/projects/{id:guid}/takeoff", Get)
            .WithName("GetProjectTakeoff")
            .WithTags("Takeoff")
            .ProducesProblem(StatusCodes.Status404NotFound);
        return routes;
    }

    private static async Task<Results<Ok<ProjectTakeoff>, ProblemHttpResult>> Get(
        Guid id,
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        ImportedModels models,
        CancellationToken cancellation) =>
        await models.ProjectAsync(id, visitor, cancellation) is { } project
            ? TypedResults.Ok(ProjectTakeoffCalculator.Calculate(project.Models, project.CountRepetitions))
            : ImportedModels.ProjectNotFound();
}

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Volumetra.Common;

namespace Volumetra.Costs;

internal static class CostEndpoints
{
    public const string UploadPolicy = "sinapi-upload";

    private const int MaxResults = 20;

    public static void Map(IEndpointRouteBuilder routes, CostOptions options)
    {
        var references = routes.MapGroup("/api/cost-references").WithTags("Costs");
        references.MapGet("/", async (
                [FromHeader(Name = Visitor.Header)] Guid visitor, CostReferences all, CancellationToken cancellation) =>
                TypedResults.Ok(await all.ListAsync(visitor, cancellation)))
            .WithName("ListCostReferences");
        references.MapPost("/", Upload)
            .WithName("UploadSinapi")
            .DisableAntiforgery()
            .RequireRateLimiting(UploadPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(options.MaxFileBytes))
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        references.MapPost("/months", Publish)
            .WithName("PublishSinapiMonth")
            .DisableAntiforgery()
            .RequireRateLimiting(UploadPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(options.MaxFileBytes))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        references.MapGet("/{reference}/compositions", Search)
            .WithName("SearchCompositions")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<CostReference>, ProblemHttpResult>> Upload(
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        IFormFile file,
        [FromForm] string state,
        [FromForm] SinapiBasis basis,
        CostReferences references,
        CostTelemetry telemetry,
        CancellationToken cancellation)
    {
        ReferenceFile read;
        try
        {
            await using var content = file.OpenReadStream();
            read = telemetry.Reading(file.Length, () => SinapiWorkbook.Read(content, state, basis));
        }
        catch (InvalidDataException)
        {
            return NotSinapi();
        }

        return await references.SaveAsync(visitor, read, cancellation)
            ? TypedResults.Ok(read.Reference)
            : Problem(StatusCodes.Status429TooManyRequests, "reference-limit", "O limite de tabelas de preço foi atingido");
    }

    private static async Task<Results<Ok<PublishedMonth>, ProblemHttpResult>> Publish(
        [FromHeader(Name = Visitor.Header)] Guid visitor, IFormFile file, SinapiPublisher publisher)
    {
        if (!publisher.IsPublisher(visitor))
        {
            return Problem(StatusCodes.Status403Forbidden, "not-publisher", "Este navegador não publica tabelas para todos");
        }

        try
        {
            await using var content = file.OpenReadStream();
            return TypedResults.Ok(await publisher.PublishAsync(content, file.Length, CancellationToken.None));
        }
        catch (InvalidDataException)
        {
            return NotSinapi();
        }
    }

    private static ProblemHttpResult NotSinapi() =>
        Problem(StatusCodes.Status422UnprocessableEntity, "not-sinapi", "O arquivo não é a planilha de referência do SINAPI");

    private static async Task<Results<Ok<IReadOnlyList<Composition>>, ProblemHttpResult>> Search(
        string reference,
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        CostReferences references,
        CancellationToken cancellation,
        string search = "",
        string[]? unit = null) =>
        await references.FindAsync(visitor, reference, cancellation) is { } table
            ? TypedResults.Ok(table.Search(search.Length <= 100 ? search : search[..100], unit ?? [], MaxResults))
            : Problem(StatusCodes.Status404NotFound, "unknown-reference", "Referência de preços não encontrada");

    private static ProblemHttpResult Problem(int status, string code, string title) =>
        TypedResults.Problem(statusCode: status, title: title, extensions: new Dictionary<string, object?> { ["code"] = code });
}

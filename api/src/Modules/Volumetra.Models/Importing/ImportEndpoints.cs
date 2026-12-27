using System.IO.Compression;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Volumetra.Common;
using Volumetra.Models.Ifc;

namespace Volumetra.Models.Importing;

internal static class ImportEndpoints
{
    public const string UploadPolicy = "upload";

    private const int MultipartOverheadBytes = 16 * 1024;

    public static void Map(IEndpointRouteBuilder routes, ImportOptions options)
    {
        var imports = routes.MapGroup("/api/imports").WithTags("Imports");
        imports.AddEndpointFilter<SchemaFilter>();

        imports.MapPost("/", Create)
            .WithName("CreateImport")
            .DisableAntiforgery()
            .RequireRateLimiting(UploadPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(options.MaxCompressedBytes + MultipartOverheadBytes))
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        imports.MapGet("/", List).WithName("ListImports");

        imports.MapGet("/{id:guid}", Get)
            .WithName("GetImport")
            .ProducesProblem(StatusCodes.Status404NotFound);

        imports.MapGet("/{id:guid}/events", Follow)
            .WithName("FollowImport")
            .DisableHttpMetrics()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Accepted<ImportView>, Ok<ImportView>, ProblemHttpResult>> Create(
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        IFormFile file,
        ImportAdmission admission,
        IOptions<ImportOptions> options,
        HttpContext http,
        ImportTelemetry telemetry,
        CancellationToken cancellation)
    {
        if (file.Length > options.Value.MaxCompressedBytes)
        {
            telemetry.Answered(nameof(IfcRejection.TooLarge));
            return ImportProblems.Rejected(IfcRejection.TooLarge);
        }

        IfcInspection inspection;
        try
        {
            await using var gzip = new GZipStream(file.OpenReadStream(), CompressionMode.Decompress);
            inspection = await IfcInspector.InspectAsync(gzip, options.Value.MaxFileBytes, cancellation);
        }
        catch (InvalidDataException)
        {
            telemetry.Answered(nameof(ImportProblems.NotGzip));
            return ImportProblems.NotGzip();
        }

        if (inspection.Rejection is { } rejection)
        {
            telemetry.Answered(rejection.ToString());
            return ImportProblems.Rejected(rejection, inspection.Line);
        }

        var (outcome, import) = await admission.AdmitAsync(new(visitor, ClientNetwork.Of(http)), file, inspection, cancellation);
        telemetry.Answered(outcome.ToString());
        return outcome switch
        {
            AdmissionOutcome.Created => TypedResults.Accepted($"/api/imports/{import!.Id}", import),
            AdmissionOutcome.AlreadySent => TypedResults.Ok(import),
            AdmissionOutcome.VisitorLimitReached => ImportProblems.VisitorLimitReached(),
            AdmissionOutcome.NetworkLimitReached => ImportProblems.NetworkLimitReached(),
            AdmissionOutcome.DailyLimitReached => ImportProblems.DailyLimitReached(),
            AdmissionOutcome.StorageFull => ImportProblems.StorageFull(),
            _ => throw new InvalidOperationException($"Resultado de admissão desconhecido: {outcome}."),
        };
    }

    private static async Task<ImportList> List(
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        ModelsDbContext context,
        IOptions<ImportOptions> settings,
        TimeProvider clock,
        CancellationToken cancellation)
    {
        var options = settings.Value;
        var now = clock.GetUtcNow();
        var imports = await context.VisibleTo(visitor, now)
            .OrderByDescending(import => import.CreatedAt)
            .ToListAsync(cancellation);
        var sent = await context.Uploads
            .Where(upload => upload.VisitorId == visitor && upload.CountsUntil > now)
            .Select(upload => upload.SizeBytes)
            .ToListAsync(cancellation);
        return new(
            new(
                options.MaxFileBytes,
                options.MaxCompressedBytes,
                options.PerVisitor,
                options.PerVisitorBytes,
                (int)options.Window.TotalHours),
            Math.Max(0, options.PerVisitor - sent.Count),
            Math.Max(0, options.PerVisitorBytes - sent.Sum()),
            [.. imports.Select(import => ImportView.From(import))]);
    }

    private static async Task<Results<Ok<ImportView>, ProblemHttpResult>> Get(
        Guid id,
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        ModelsDbContext context,
        TimeProvider clock,
        CancellationToken cancellation) =>
        await Find(context, id, visitor, clock, cancellation) is { } view ? TypedResults.Ok(view) : ImportedModels.NotFound();

    private static async Task<Results<ServerSentEventsResult<ImportView>, ProblemHttpResult>> Follow(
        Guid id,
        [FromHeader(Name = Visitor.Header)] Guid visitor,
        IDbContextFactory<ModelsDbContext> contexts,
        ImportUpdates updates,
        TimeProvider clock,
        CancellationToken cancellation)
    {
        async Task<ImportView?> ReadSaved()
        {
            await using var context = await contexts.CreateDbContextAsync(cancellation);
            return await Find(context, id, visitor, clock, cancellation);
        }

        return await ReadSaved() is null
            ? ImportedModels.NotFound()
            : TypedResults.ServerSentEvents(updates.Follow(id, ReadSaved, cancellation));
    }

    private static async Task<ImportView?> Find(
        ModelsDbContext context, Guid id, Guid visitor, TimeProvider clock, CancellationToken cancellation) =>
        await context.VisibleTo(visitor, clock.GetUtcNow()).SingleOrDefaultAsync(import => import.Id == id, cancellation) is { } import
            ? ImportView.From(import)
            : null;
}

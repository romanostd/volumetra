using System.IO.Compression;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volumetra.Models.Ifc;

namespace Volumetra.Models.Importing;

internal static class ImportEndpoints
{
    public const string VisitorHeader = "X-Visitor";
    public const string UploadPolicy = "upload";

    // Folga para as bordas do multipart, que não fazem parte do arquivo.
    private const int FormOverhead = 16 * 1024;

    // Número qualquer, só nosso: identifica no Postgres a trava que põe os envios em fila.
    private const long AdmissionLock = 0x564F4C55;

    public static void Map(IEndpointRouteBuilder routes, ImportOptions options)
    {
        var imports = routes.MapGroup("/api/imports").WithTags("Imports");
        imports.AddEndpointFilter(async (context, next) =>
        {
            var schema = context.HttpContext.RequestServices.GetRequiredService<ModelsSchema>();
            await schema.EnsureAsync(context.HttpContext.RequestAborted);
            return await next(context);
        });

        imports.MapPost("/", Create)
            .WithName("CreateImport")
            // A proteção contra CSRF existe para cookies; aqui quem identifica é um cabeçalho.
            .DisableAntiforgery()
            .RequireRateLimiting(UploadPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(options.MaxCompressedBytes + FormOverhead))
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
            .ProducesProblem(StatusCodes.Status404NotFound);

        imports.MapGet("/{id:guid}/elements", Elements)
            .WithName("GetImportElements")
            .Produces<IReadOnlyList<BuildingElement>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Accepted<ImportView>, Ok<ImportView>, ProblemHttpResult>> Create(
        [FromHeader(Name = VisitorHeader)] Guid visitor,
        IFormFile file,
        ModelsDbContext context,
        ImportUpdates updates,
        IOptions<ImportOptions> settings,
        TimeProvider clock,
        CancellationToken cancellation)
    {
        var options = settings.Value;
        if (file.Length > options.MaxCompressedBytes)
        {
            return Reject(IfcRejection.TooLarge);
        }

        IfcInspection inspection;
        try
        {
            await using var gzip = new GZipStream(file.OpenReadStream(), CompressionMode.Decompress);
            inspection = await IfcInspector.InspectAsync(gzip, options.MaxFileBytes, cancellation);
        }
        catch (InvalidDataException)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Envie o IFC compactado em gzip",
                extensions: Code("not-gzip"));
        }

        if (inspection.Rejection is { } rejection)
        {
            return Reject(rejection, inspection.Line);
        }

        // Sem a trava, dois envios simultâneos passariam juntos pela contagem dos limites.
        await using var transaction = await context.Database.BeginTransactionAsync(cancellation);
        await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({AdmissionLock})", cancellation);
        var now = clock.GetUtcNow();
        await context.Imports.Where(import => import.ExpiresAt <= now).ExecuteDeleteAsync(cancellation);

        var existing = await context.Imports.AsNoTracking().SingleOrDefaultAsync(
            import => import.VisitorId == visitor && import.ContentHash == inspection.Hash, cancellation);
        if (existing is not null)
        {
            // Também cobre quem reenviou porque a conexão caiu antes da resposta.
            return TypedResults.Ok(ImportView.From(existing));
        }

        if (await context.Imports.CountAsync(import => import.VisitorId == visitor, cancellation) >= options.PerVisitor)
        {
            return LimitReached("visitor-limit", "Você já usou os envios das últimas 24 horas");
        }

        if (await context.Imports.CountAsync(cancellation) >= options.PerDay)
        {
            return LimitReached("daily-limit", "O site atingiu o limite diário de envios");
        }

        var created = new Import(
            visitor, ShortName(file.FileName), inspection.Hash, inspection.Schema, inspection.Size, now, options.Retention);
        context.Add(created);
        using (var content = new MemoryStream((int)file.Length))
        {
            await file.CopyToAsync(content, cancellation);
            context.Add(new ImportFile(created.Id, content.ToArray()));
        }

        await context.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        updates.SignalWork();
        return TypedResults.Accepted($"/api/imports/{created.Id}", ImportView.From(created));
    }

    private static async Task<ImportList> List(
        [FromHeader(Name = VisitorHeader)] Guid visitor,
        ModelsDbContext context,
        IOptions<ImportOptions> settings,
        TimeProvider clock,
        CancellationToken cancellation)
    {
        var options = settings.Value;
        var imports = await Visible(context, visitor, clock)
            .OrderByDescending(import => import.CreatedAt)
            .ToListAsync(cancellation);
        return new(
            new(options.MaxFileBytes, options.MaxCompressedBytes, options.PerVisitor, (int)options.Retention.TotalHours),
            Math.Max(0, options.PerVisitor - imports.Count),
            [.. imports.Select(import => ImportView.From(import))]);
    }

    private static async Task<Results<Ok<ImportView>, ProblemHttpResult>> Get(
        Guid id,
        [FromHeader(Name = VisitorHeader)] Guid visitor,
        ModelsDbContext context,
        TimeProvider clock,
        CancellationToken cancellation) =>
        await Find(context, id, visitor, clock, cancellation) is { } view ? TypedResults.Ok(view) : NotFound();

    private static async Task<Results<ServerSentEventsResult<ImportView>, ProblemHttpResult>> Follow(
        Guid id,
        [FromHeader(Name = VisitorHeader)] Guid visitor,
        IDbContextFactory<ModelsDbContext> contexts,
        ImportUpdates updates,
        TimeProvider clock,
        CancellationToken cancellation)
    {
        // Um contexto por leitura: a resposta pode ficar aberta por minutos e não deve segurar conexão.
        async Task<ImportView?> ReadSaved()
        {
            await using var context = await contexts.CreateDbContextAsync(cancellation);
            return await Find(context, id, visitor, clock, cancellation);
        }

        return await ReadSaved() is null
            ? NotFound()
            : TypedResults.ServerSentEvents(updates.Follow(id, ReadSaved, cancellation));
    }

    private static async Task<IResult> Elements(
        Guid id,
        [FromHeader(Name = VisitorHeader)] Guid visitor,
        ModelsDbContext context,
        TimeProvider clock,
        CancellationToken cancellation)
    {
        var json = await Visible(context, visitor, clock)
            .Where(import => import.Id == id)
            .Join(context.Results, import => import.Id, result => result.ImportId, (_, result) => result.ElementsJson)
            .SingleOrDefaultAsync(cancellation);
        return json is null ? NotFound() : TypedResults.Text(json, "application/json");
    }

    private static async Task<ImportView?> Find(
        ModelsDbContext context, Guid id, Guid visitor, TimeProvider clock, CancellationToken cancellation) =>
        await Visible(context, visitor, clock).SingleOrDefaultAsync(import => import.Id == id, cancellation) is { } import
            ? ImportView.From(import)
            : null;

    /// <summary>Cada visitante só enxerga o que enviou, e o que venceu some antes mesmo de ser apagado.</summary>
    private static IQueryable<Import> Visible(ModelsDbContext context, Guid visitor, TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        return context.Imports.AsNoTracking().Where(import => import.VisitorId == visitor && import.ExpiresAt > now);
    }

    private static ProblemHttpResult Reject(IfcRejection rejection, int? line = null)
    {
        var (status, code, title) = rejection switch
        {
            IfcRejection.TooLarge => (StatusCodes.Status413PayloadTooLarge, "too-large", "O arquivo passa do limite"),
            IfcRejection.NotIfc => (StatusCodes.Status422UnprocessableEntity, "not-ifc", "O arquivo não é um IFC"),
            IfcRejection.UnsupportedSchema => (
                StatusCodes.Status422UnprocessableEntity, "unsupported-schema", "Só são aceitos IFC2x3, IFC4 e IFC4.3"),
            IfcRejection.Malformed => (
                StatusCodes.Status422UnprocessableEntity, "malformed", $"O IFC tem um erro de escrita na linha {line}"),
            IfcRejection.Truncated => (StatusCodes.Status422UnprocessableEntity, "truncated", "O IFC está incompleto"),
            _ => throw new ArgumentOutOfRangeException(nameof(rejection), rejection, null),
        };
        var extensions = Code(code);
        if (line is not null)
        {
            extensions["line"] = line;
        }

        return TypedResults.Problem(statusCode: status, title: title, extensions: extensions);
    }

    private static ProblemHttpResult LimitReached(string code, string title) =>
        TypedResults.Problem(statusCode: StatusCodes.Status429TooManyRequests, title: title, extensions: Code(code));

    private static ProblemHttpResult NotFound() => TypedResults.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Importação não encontrada",
        detail: "Ela pode ter vencido ou ter sido feita em outro navegador.",
        extensions: Code("not-found"));

    /// <summary>O site traduz pelo código, e não pelo título.</summary>
    private static Dictionary<string, object?> Code(string code) => new() { ["code"] = code };

    private static string ShortName(string fileName)
    {
        var name = Path.GetFileName(fileName);
        return name.Length <= 200 ? name : name[..200];
    }
}

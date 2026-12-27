using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Volumetra.Common;
using Volumetra.Models.Importing;
using Volumetra.Models.Projects;

namespace Volumetra.Models;

public sealed class ImportedModels
{
    private readonly IDbContextFactory<ModelsDbContext> _contexts;
    private readonly DatabaseSchema<ModelsDbContext> _schema;
    private readonly TimeProvider _clock;

    internal ImportedModels(IDbContextFactory<ModelsDbContext> contexts, DatabaseSchema<ModelsDbContext> schema, TimeProvider clock) =>
        (_contexts, _schema, _clock) = (contexts, schema, clock);

    public async Task<IReadOnlyList<BuildingElement>?> ElementsAsync(Guid import, Guid visitor, CancellationToken cancellation)
    {
        await _schema.EnsureAsync(cancellation);
        await using var context = await _contexts.CreateDbContextAsync(cancellation);
        var json = await context.VisibleTo(visitor, _clock.GetUtcNow())
            .Where(visible => visible.Id == import && visible.Reader == Import.CurrentReader)
            .Join(context.Results, visible => visible.Id, result => result.ImportId, (_, result) => result.ElementsJson)
            .SingleOrDefaultAsync(cancellation);
        return json is null ? null : Deserialize(json);
    }

    public async Task<ProjectModels?> ProjectAsync(Guid id, Guid visitor, CancellationToken cancellation)
    {
        await _schema.EnsureAsync(cancellation);
        await using var context = await _contexts.CreateDbContextAsync(cancellation);
        if (await new ProjectStore(context, _clock).FindAsync(id, visitor, cancellation) is not { } project)
        {
            return null;
        }

        var ids = project.Models.Select(model => model.Id).ToList();
        var results = await context.Results
            .Where(result => ids.Contains(result.ImportId))
            .ToDictionaryAsync(result => result.ImportId, result => result.ElementsJson, cancellation);
        return project.Models.All(model => !model.Outdated && results.ContainsKey(model.Id))
            ? new(
                project.Name,
                project.CountRepetitions,
                [.. project.Models.Select(model => new ModelElements(
                    model.Id.ToString(), model.FileName, Deserialize(results[model.Id])))])
            : null;
    }

    public static ProblemHttpResult ProjectNotFound() => TypedResults.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Projeto não encontrado",
        detail: "Ele vence junto com o primeiro dos seus arquivos e só abre no navegador que o criou.",
        extensions: new Dictionary<string, object?> { ["code"] = "not-found" });

    public static ProblemHttpResult NotFound() => TypedResults.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Importação não encontrada",
        detail: "Ela pode ter vencido ou ter sido feita em outro navegador.",
        extensions: new Dictionary<string, object?> { ["code"] = "not-found" });

    private static List<BuildingElement> Deserialize(string json) =>
        JsonSerializer.Deserialize<List<BuildingElement>>(json, JsonSerializerOptions.Web)!;
}

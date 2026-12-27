using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Volumetra.Common;
using Volumetra.Models.Importing;

namespace Volumetra.Models;

/// <summary>Por aqui os outros módulos leem o que foi importado, sem conhecer as tabelas.</summary>
public sealed class ImportedModels
{
    private readonly IDbContextFactory<ModelsDbContext> _contexts;
    private readonly DatabaseSchema<ModelsDbContext> _schema;
    private readonly TimeProvider _clock;

    internal ImportedModels(IDbContextFactory<ModelsDbContext> contexts, DatabaseSchema<ModelsDbContext> schema, TimeProvider clock) =>
        (_contexts, _schema, _clock) = (contexts, schema, clock);

    /// <returns>Null quando a importação não existe, venceu, não terminou, é de outro visitante ou foi lida por uma versão anterior.</returns>
    public async Task<IReadOnlyList<BuildingElement>?> ElementsAsync(Guid import, Guid visitor, CancellationToken cancellation)
    {
        await _schema.EnsureAsync(cancellation);
        await using var context = await _contexts.CreateDbContextAsync(cancellation);
        var json = await ImportEndpoints.Visible(context, visitor, _clock)
            .Where(visible => visible.Id == import && visible.Reader == Import.CurrentReader)
            .Join(context.Results, visible => visible.Id, result => result.ImportId, (_, result) => result.ElementsJson)
            .SingleOrDefaultAsync(cancellation);
        return json is null ? null : JsonSerializer.Deserialize<List<BuildingElement>>(json, JsonSerializerOptions.Web);
    }

    public static ProblemHttpResult NotFound() => TypedResults.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Importação não encontrada",
        detail: "Ela pode ter vencido ou ter sido feita em outro navegador.",
        extensions: new Dictionary<string, object?> { ["code"] = "not-found" });
}

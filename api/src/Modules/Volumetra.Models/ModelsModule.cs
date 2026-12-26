using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Volumetra.Models;

/// <summary>Modelos: guarda e lê os arquivos IFC.</summary>
public static class ModelsModule
{
    public static IServiceCollection AddModelsModule(this IServiceCollection services, string modelPath)
    {
        // Lê o IFC na subida: um arquivo inválido derruba a API aqui, não no primeiro clique.
        return services.AddSingleton(SampleModel.Load(modelPath));
    }

    public static IEndpointRouteBuilder MapModelsModule(this IEndpointRouteBuilder routes)
    {
        // O navegador recebe o mesmo arquivo que a API leu.
        routes.MapGet("/api/model", (SampleModel model) => Results.File(model.Path, "application/x-step"));

        routes.MapGet("/api/elements", (SampleModel model) => model.Elements.Values);

        routes.MapGet("/api/elements/{globalId}", (string globalId, SampleModel model) =>
            model.Elements.TryGetValue(globalId, out var element)
                ? Results.Ok(element)
                : Results.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Elemento não encontrado",
                    detail: $"O modelo não tem um elemento com o GlobalId {globalId}."));

        return routes;
    }
}

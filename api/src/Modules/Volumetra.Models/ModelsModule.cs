using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Volumetra.Models.Ifc;

namespace Volumetra.Models;

/// <summary>Modelos: lê os elementos dos arquivos IFC.</summary>
public static class ModelsModule
{
    public static IServiceCollection AddModelsModule(this IServiceCollection services)
    {
        // Falha na subida: descobrir isso no primeiro arquivo seria tarde.
        IfcElementReader.RequireCultureData();
        return services;
    }

    /// <summary>Lê um IFC do disco e escreve os elementos em JSON, como a API os devolve.</summary>
    public static async Task WriteElementsAsync(string path, Stream output)
    {
        await using var file = File.OpenRead(path);
        var inspection = await IfcInspector.InspectAsync(file, long.MaxValue, CancellationToken.None);
        if (inspection.Rejection is { } rejection)
        {
            throw new InvalidDataException($"{path}: {rejection}, linha {inspection.Line}.");
        }

        file.Position = 0;
        var content = IfcElementReader.Read(file, inspection.Schema, inspection.Size);
        if (content.Problems > 0)
        {
            throw new InvalidDataException($"{path}: {content.Problems} trechos não puderam ser lidos.");
        }

        await JsonSerializer.SerializeAsync(output, content.Elements, JsonSerializerOptions.Web);
    }
}

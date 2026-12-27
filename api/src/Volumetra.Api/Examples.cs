using System.Text.Json;
using Volumetra.Budgets;
using Volumetra.Costs;
using Volumetra.Models;
using Volumetra.Takeoff;

namespace Volumetra.Api;

internal static class Examples
{
    public static async Task WriteAsync(string[] args, Stream output)
    {
        switch (args)
        {
            case ["budget", var choices, .. { Length: > 0 } files]:
                await JsonSerializer.SerializeAsync(
                    output,
                    BudgetsModule.CalculateFile(
                        (await MeasureAsync(files)).Models,
                        await File.ReadAllTextAsync(choices),
                        PublishedReferences.Load(PublishedReferences.DefaultDirectory)),
                    JsonSerializerOptions.Web);
                break;
            case ["takeoff", .. { Length: > 0 } files]:
                await JsonSerializer.SerializeAsync(output, await MeasureAsync(files), JsonSerializerOptions.Web);
                break;
            default:
                throw new ArgumentException("Use takeoff id=arquivo.ifc... ou budget escolhas.json id=arquivo.ifc...");
        }
    }

    private static async Task<ProjectTakeoff> MeasureAsync(string[] files)
    {
        var models = new List<ModelElements>();
        foreach (var file in files)
        {
            var (id, path) = file.Split('=', 2) is [var key, var value] ? (key, value) : throw new ArgumentException(file);
            models.Add(new(id, id, await ModelsModule.ReadFileAsync(path)));
        }

        return ProjectTakeoffCalculator.Calculate(models, countRepetitions: false);
    }
}

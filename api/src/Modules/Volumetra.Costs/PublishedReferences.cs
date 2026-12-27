using System.Text.Json;

namespace Volumetra.Costs;

public sealed class PublishedReferences(IEnumerable<ReferenceFile> files)
{
    public IReadOnlyList<PriceTable> Tables { get; } = [.. files
        .OrderByDescending(file => file.Reference.Month, StringComparer.Ordinal)
        .ThenBy(file => file.Reference.Id, StringComparer.Ordinal)
        .Select(file => new PriceTable(file))];

    public static string DefaultDirectory => Path.Combine(AppContext.BaseDirectory, "References");

    public static PublishedReferences Load(string directory) =>
        new(Directory.EnumerateFiles(directory, "*.json").Select(Read).ToList());

    public PriceTable? Find(string id) => Tables.FirstOrDefault(table => table.Reference.Id == id);

    private static ReferenceFile Read(string path)
    {
        var file = JsonSerializer.Deserialize<ReferenceFile>(File.ReadAllBytes(path), JsonSerializerOptions.Web)
            ?? throw new InvalidDataException($"{path} está vazio.");
        return file.Reference.Id == Path.GetFileNameWithoutExtension(path)
            ? file
            : throw new InvalidDataException($"{path} traz a referência {file.Reference.Id}.");
    }
}

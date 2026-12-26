namespace Volumetra.Models;

internal sealed record SampleModel(string Path, IReadOnlyDictionary<string, BuildingElement> Elements)
{
    // GlobalId diferencia maiúsculas de minúsculas.
    public static SampleModel Load(string path) =>
        new(path, IfcElementReader.Read(path).ToDictionary(element => element.GlobalId, StringComparer.Ordinal));
}

using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class ModuleBoundariesTests
{
    // Volumetra.Common não é módulo: é só o que todo módulo com banco ou visitante precisa.
    // Quem pode usar quem. Uma seta nova é uma decisão de arquitetura, não um detalhe de build.
    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        ["Volumetra.Models"] = ["Volumetra.Common"],
        ["Volumetra.Takeoff"] = ["Volumetra.Models"],
        ["Volumetra.Costs"] = ["Volumetra.Common"],
        ["Volumetra.Budgets"] = ["Volumetra.Common", "Volumetra.Costs", "Volumetra.Takeoff"],
    };

    [Fact]
    public void Modules_reference_only_the_modules_they_are_allowed_to()
    {
        var actual = Directory
            .EnumerateFiles(ModulesDirectory(), "*.csproj", SearchOption.AllDirectories)
            .ToDictionary(path => Path.GetFileNameWithoutExtension(path), ReferencedProjects);

        Assert.Equal(Allowed.Keys.Order(), actual.Keys.Order());
        Assert.All(actual, module => Assert.Equal(Allowed[module.Key], module.Value));
    }

    // Lê o projeto, e não o assembly: o compilador omite do assembly a referência ainda não usada.
    private static string[] ReferencedProjects(string projectPath) =>
        [.. XDocument.Load(projectPath)
            .Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension(reference.Attribute("Include")!.Value))
            .Order()];

    private static string ModulesDirectory([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath("../../src/Modules", Path.GetDirectoryName(thisFile)!);
}

using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class OpenApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    /// <summary>
    /// O contrato fica no repositório porque os tipos do site saem dele. Para atualizar depois de uma
    /// mudança intencional: UPDATE_CONTRACT=1 dotnet test, e npm run api:types em web/.
    /// </summary>
    [Fact]
    public async Task Contract_in_the_repository_is_the_one_the_api_serves()
    {
        using var client = factory.CreateClient();
        var served = await client.GetStringAsync("/openapi/v1.json", TestContext.Current.CancellationToken);
        served = served.ReplaceLineEndings("\n").TrimEnd() + "\n";
        if (Environment.GetEnvironmentVariable("UPDATE_CONTRACT") == "1")
        {
            await File.WriteAllTextAsync(ContractPath(), served, TestContext.Current.CancellationToken);
        }

        Assert.Equal(await File.ReadAllTextAsync(ContractPath(), TestContext.Current.CancellationToken), served);
    }

    private static string ContractPath([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath("../../openapi.json", Path.GetDirectoryName(thisFile)!);
}

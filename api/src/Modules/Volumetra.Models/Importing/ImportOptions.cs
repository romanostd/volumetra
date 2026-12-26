namespace Volumetra.Models.Importing;

/// <summary>Limites do envio, configuráveis na seção "Imports".</summary>
internal sealed class ImportOptions
{
    public long MaxFileBytes { get; init; } = 30 * 1024 * 1024;

    /// <summary>Um IFC de texto encolhe cerca de cinco vezes; daqui para cima, há algo estranho nele.</summary>
    public long MaxCompressedBytes { get; init; } = 12 * 1024 * 1024;

    public int PerVisitor { get; init; } = 3;

    public int PerDay { get; init; } = 30;

    /// <summary>Também é a janela em que os dois limites acima contam os envios.</summary>
    public TimeSpan Retention { get; init; } = TimeSpan.FromHours(24);

    public TimeSpan Lease { get; init; } = TimeSpan.FromMinutes(2);
}

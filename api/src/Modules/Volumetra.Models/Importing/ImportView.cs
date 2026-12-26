namespace Volumetra.Models.Importing;

/// <param name="Progress">De 0 a 100. Só existe enquanto o arquivo está sendo lido.</param>
/// <param name="Problems">Trechos do arquivo que não puderam ser lidos.</param>
/// <param name="Outdated">Lido por uma versão anterior do site: é preciso enviar o arquivo de novo.</param>
public sealed record ImportView(
    Guid Id,
    string FileName,
    long SizeBytes,
    ImportStatus Status,
    int Progress,
    ImportFailure? Failure,
    int? Elements,
    int Problems,
    bool Outdated,
    DateTimeOffset ExpiresAt)
{
    internal static ImportView From(Import import, int progress = 0) => new(
        import.Id,
        import.FileName,
        import.SizeBytes,
        import.Status,
        progress,
        import.Failure,
        import.Elements,
        import.Problems,
        import.IsOutdated,
        import.ExpiresAt);
}

/// <param name="Remaining">Envios que este visitante ainda pode fazer agora.</param>
public sealed record ImportList(ImportLimits Limits, int Remaining, IReadOnlyList<ImportView> Imports);

public sealed record ImportLimits(long MaxFileBytes, long MaxCompressedBytes, int PerVisitor, int RetentionHours);

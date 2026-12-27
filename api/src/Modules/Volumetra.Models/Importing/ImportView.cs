using System.ComponentModel;

namespace Volumetra.Models.Importing;

public sealed record ImportView(
    Guid Id,
    string FileName,
    long SizeBytes,
    ImportStatus Status,
    [property: Description("De 0 a 100. Só existe enquanto o arquivo está sendo lido.")] int Progress,
    ImportFailure? Failure,
    int? Elements,
    [property: Description("Trechos do arquivo que não puderam ser lidos.")] int Problems,
    [property: Description("Lido por uma versão anterior do site: é preciso enviar o arquivo de novo.")] bool Outdated,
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

public sealed record ImportList(
    ImportLimits Limits,
    [property: Description("Envios que este visitante ainda pode fazer agora.")] int Remaining,
    [property: Description("Bytes, já descompactados, que ele ainda pode enviar agora.")] long RemainingBytes,
    IReadOnlyList<ImportView> Imports);

public sealed record ImportLimits(
    long MaxFileBytes, long MaxCompressedBytes, int PerVisitor, long PerVisitorBytes, int RetentionHours);

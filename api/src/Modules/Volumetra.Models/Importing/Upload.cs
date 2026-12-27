namespace Volumetra.Models.Importing;

internal sealed record Upload(
    Guid Id, Guid VisitorId, string? NetworkHash, long SizeBytes, DateTimeOffset CountsUntil);

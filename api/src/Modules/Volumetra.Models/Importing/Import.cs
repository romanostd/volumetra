using System.Text.Json.Serialization;

namespace Volumetra.Models.Importing;

[JsonConverter(typeof(JsonStringEnumConverter<ImportStatus>))]
public enum ImportStatus
{
    Queued,
    Processing,
    Completed,
    Failed,
}

[JsonConverter(typeof(JsonStringEnumConverter<ImportFailure>))]
public enum ImportFailure
{
    Unreadable,

    TooComplex,

    Interrupted,
}

internal sealed class Import
{
    public const int MaxAttempts = 3;

    public const int CurrentReader = 1;

    private Import()
    {
    }

    public Import(
        Guid visitorId, string? traceParent, string fileName, string hash, string schema, long size, DateTimeOffset now, TimeSpan retention)
    {
        VisitorId = visitorId;
        TraceParent = traceParent;
        FileName = fileName;
        ContentHash = hash;
        Schema = schema;
        SizeBytes = size;
        CreatedAt = now;
        ExpiresAt = now + retention;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid VisitorId { get; private set; }
    public string? TraceParent { get; private set; }
    public string FileName { get; private set; } = "";
    public string ContentHash { get; private set; } = "";
    public string Schema { get; private set; } = "";
    public long SizeBytes { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }

    public ImportStatus Status { get; private set; }
    public ImportFailure? Failure { get; private set; }

    public int Attempt { get; private set; }

    public DateTimeOffset? LeaseUntil { get; private set; }

    public int? Elements { get; private set; }
    public int Problems { get; private set; }

    public int Reader { get; private set; }

    public bool IsOutdated => Status == ImportStatus.Completed && Reader != CurrentReader;

    public bool IsFinished => Status is ImportStatus.Completed or ImportStatus.Failed;

    public void ReadAgain(DateTimeOffset now)
    {
        if (!IsOutdated)
        {
            throw new InvalidOperationException($"A importação {Id} já foi lida por esta versão.");
        }

        Status = ImportStatus.Queued;
        CreatedAt = now;
        Attempt = 0;
        Elements = null;
        Problems = 0;
    }

    public bool TryStart(DateTimeOffset now, TimeSpan lease)
    {
        if (IsFinished || LeaseUntil > now)
        {
            throw new InvalidOperationException($"A importação {Id} já terminou ou está em processamento.");
        }

        if (Attempt == MaxAttempts)
        {
            Fail(ImportFailure.Interrupted);
            return false;
        }

        Status = ImportStatus.Processing;
        Attempt++;
        LeaseUntil = now + lease;
        return true;
    }

    public void Complete(int elements, int problems)
    {
        Finish(ImportStatus.Completed);
        Reader = CurrentReader;
        Elements = elements;
        Problems = problems;
    }

    public void Fail(ImportFailure failure)
    {
        Finish(ImportStatus.Failed);
        Failure = failure;
    }

    private void Finish(ImportStatus status)
    {
        if (IsFinished)
        {
            throw new InvalidOperationException($"A importação {Id} já terminou.");
        }

        Status = status;
        LeaseUntil = null;
    }
}

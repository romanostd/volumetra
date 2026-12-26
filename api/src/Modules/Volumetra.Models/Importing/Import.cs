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
    /// <summary>O leitor de IFC recusou o conteúdo.</summary>
    Unreadable,

    /// <summary>O modelo não coube na memória da hospedagem.</summary>
    TooComplex,

    /// <summary>O processamento caiu em todas as tentativas.</summary>
    Interrupted,
}

/// <summary>Um IFC enviado e o andamento da leitura dele.</summary>
internal sealed class Import
{
    public const int MaxAttempts = 3;

    /// <summary>Aumentar quando mudar o que se guarda de cada elemento: o resultado antigo não serve mais.</summary>
    public const int CurrentReader = 1;

    private Import()
    {
    }

    public Import(Guid visitorId, string fileName, string hash, string schema, long size, DateTimeOffset now, TimeSpan retention)
    {
        VisitorId = visitorId;
        FileName = fileName;
        ContentHash = hash;
        Schema = schema;
        SizeBytes = size;
        CreatedAt = now;
        ExpiresAt = now + retention;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid VisitorId { get; private set; }
    public string FileName { get; private set; } = "";
    public string ContentHash { get; private set; } = "";
    public string Schema { get; private set; } = "";
    public long SizeBytes { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }

    public ImportStatus Status { get; private set; }
    public ImportFailure? Failure { get; private set; }

    /// <summary>
    /// Conta as tentativas e identifica a atual: quem perdeu a reserva não consegue mais gravar resultado.
    /// </summary>
    public int Attempt { get; private set; }

    /// <summary>Até quando o processamento é de quem o começou. Vencida, outro pode recomeçar.</summary>
    public DateTimeOffset? LeaseUntil { get; private set; }

    public int? Elements { get; private set; }
    public int Problems { get; private set; }

    /// <summary>Versão do leitor que gerou, ou vai gerar, o resultado.</summary>
    public int Reader { get; private set; }

    /// <summary>Lido por uma versão anterior. O IFC já foi apagado; só um novo envio resolve.</summary>
    public bool IsOutdated => Status == ImportStatus.Completed && Reader != CurrentReader;

    public bool IsFinished => Status is ImportStatus.Completed or ImportStatus.Failed;

    /// <returns>False quando as tentativas acabaram e a importação foi encerrada como falha.</returns>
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

using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Volumetra.Models.Importing;

internal sealed class ImportTelemetry : IDisposable
{
    public const string Name = "Volumetra.Models";

    private readonly ActivitySource _source = new(Name);
    private readonly Counter<long> _admissions;
    private readonly Histogram<double> _wait;
    private readonly Histogram<double> _duration;

    public ImportTelemetry(IMeterFactory meters)
    {
        var meter = meters.Create(Name);
        _admissions = meter.CreateCounter<long>(
            "volumetra.import.admissions", "{file}", "Arquivos enviados, por resposta dada.");
        _wait = Seconds(meter, "volumetra.import.wait", "Tempo entre o envio e o início da leitura.");
        _duration = Seconds(meter, "volumetra.import.duration", "Tempo de leitura do IFC, por resultado.");
    }

    public void Answered(string outcome) => _admissions.Add(1, new KeyValuePair<string, object?>("outcome", outcome));

    public Activity? StartReading(ImportJob job, DateTimeOffset now)
    {
        _wait.Record(Math.Max(0, (now - job.CreatedAt).TotalSeconds));
        ActivityLink[] links = ActivityContext.TryParse(job.TraceParent, null, isRemote: true, out var upload)
            ? [new(upload)]
            : [];
        var reading = _source.StartActivity(ActivityKind.Consumer, links: links, name: "import read");
        reading?.SetTag("volumetra.import.id", job.Id);
        reading?.SetTag("volumetra.import.attempt", job.Attempt);
        reading?.SetTag("volumetra.import.size", job.Size);
        reading?.SetTag("volumetra.import.schema", job.Schema);
        return reading;
    }

    public void FinishedReading(Activity? reading, ImportOutcome? outcome, TimeSpan elapsed)
    {
        var result = outcome switch
        {
            null => "Released",
            { Failure: { } failure } => failure.ToString(),
            _ => nameof(ImportStatus.Completed),
        };
        _duration.Record(elapsed.TotalSeconds, new KeyValuePair<string, object?>("outcome", result));
        reading?.SetTag("volumetra.import.outcome", result);
        reading?.SetTag("volumetra.import.elements", outcome?.Content?.Elements.Count);
        reading?.SetStatus(outcome?.Failure is null ? ActivityStatusCode.Unset : ActivityStatusCode.Error, outcome?.Failure?.ToString());
    }

    public void Dispose() => _source.Dispose();

    private static Histogram<double> Seconds(Meter meter, string name, string description) =>
        meter.CreateHistogram(name, "s", description, advice: new InstrumentAdvice<double>
        {
            HistogramBucketBoundaries = [0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60, 120, 300],
        });
}

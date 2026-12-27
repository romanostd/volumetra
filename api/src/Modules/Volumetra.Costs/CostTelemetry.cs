using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Volumetra.Costs;

internal sealed class CostTelemetry : IDisposable
{
    public const string Name = "Volumetra.Costs";

    private readonly ActivitySource _source = new(Name);
    private readonly Histogram<double> _duration;

    public CostTelemetry(IMeterFactory meters) => _duration = meters.Create(Name).CreateHistogram(
        "volumetra.sinapi.duration",
        "s",
        "Tempo de leitura da planilha do SINAPI, por resultado.",
        advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = [0.5, 1, 2.5, 5, 10, 30, 60, 90, 120] });

    public T Reading<T>(long size, Func<T> read)
    {
        using var reading = _source.StartActivity("sinapi read");
        reading?.SetTag("volumetra.sinapi.size", size);
        var started = Stopwatch.GetTimestamp();
        var outcome = "Refused";
        try
        {
            var result = read();
            outcome = "Completed";
            return result;
        }
        finally
        {
            _duration.Record(
                Stopwatch.GetElapsedTime(started).TotalSeconds, new KeyValuePair<string, object?>("outcome", outcome));
            reading?.SetTag("volumetra.sinapi.outcome", outcome);
        }
    }

    public void Dispose() => _source.Dispose();
}

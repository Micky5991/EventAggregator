using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection;
using Micky5991.EventAggregator.Interfaces;

namespace Micky5991.EventAggregator;

public static class EventAggregatorDiagnostics
{
    public const string SourceName = "micky5991.eventaggregator";
    public static ActivitySource Source { get; } = new(SourceName, typeof(IEventAggregator).Assembly.GetCustomAttribute<AssemblyVersionAttribute>()?.Version);
    public static Meter Meter { get; } = new(SourceName, typeof(IEventAggregator).Assembly.GetCustomAttribute<AssemblyVersionAttribute>()?.Version);

    private const string Prefix = "eventaggregator";

    public static Counter<long> Published { get; } = Meter.CreateCounter<long>(
        $"{Prefix}.publish.count",
        unit: "{publish}",
        description: "Amount of all publishes");

    public static Histogram<double> SubscriberDuration { get; } = Meter.CreateHistogram(
        $"{Prefix}.subscriber.duration",
        unit: "ms",
        description: "Duration of subscriber execution",
        advice: new InstrumentAdvice<double>
        {
            HistogramBucketBoundaries = [0.5, 1, 2, 5, 10, 25, 50, 100, 250, 500, 1000, 2500, 5000, 10000, 25000]
        });

    public const string TagEventType = $"{Prefix}.event.type";
    public const string TagEventHasSubscriber = $"{Prefix}.event.has_subscriber";
    public const string TagSubscriberName = $"{Prefix}.subscriber.name";
    public const string TagOptionThreadTarget = $"{Prefix}.option.thread_type";
    public const string TagOptionIgnoreCancelled = $"{Prefix}.option.ignore_cancelled";
    public const string TagOptionEventPriority = $"{Prefix}.option.event_priority";
}

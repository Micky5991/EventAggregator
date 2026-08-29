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

    public const string TagEventType = $"{Prefix}.event.type";
    public const string TagEventHasSubscriber = $"{Prefix}.event.has_subscriber";
    public const string TagHandlerName = $"{Prefix}.option.handler_name";
    public const string TagOptionThreadTarget = $"{Prefix}.option.thread_type";
    public const string TagOptionIgnoreCancelled = $"{Prefix}.option.ignore_cancelled";
    public const string TagOptionEventPriority = $"{Prefix}.option.event_priority";
}

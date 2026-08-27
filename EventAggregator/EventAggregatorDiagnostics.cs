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

    public static Counter<long> PublishCount { get; } = Meter.CreateCounter<long>("eventaggregator.meter.publishcount");
    public static Counter<long> PublishHandlesCount { get; } = Meter.CreateCounter<long>("eventaggregator.meter.publishhandlescount");

    public const string TagEventType = "eventaggregator.eventtype";
    public const string TagOptionThreadTarget = "eventaggregator.option.threadtype";
    public const string TagOptionIgnoreCancelled = "eventaggregator.option.ignorecancelled";
    public const string TagOptionEventPriority = "eventaggregator.option.eventpriority";
    public const string TagHandlerMethod = "eventaggregator.threadtype";
}

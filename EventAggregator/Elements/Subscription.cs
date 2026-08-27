using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Diagnostics;
using Micky5991.EventAggregator.Interfaces;
using Microsoft.Extensions.Logging;

namespace Micky5991.EventAggregator.Elements;

/// <summary>
/// Class that represents a single subscription.
/// </summary>
/// <typeparam name="T">Event that will be represented by this subscription.</typeparam>
public class Subscription<T> : IInternalSubscription
    where T : class, IEvent
{
    private readonly ILogger _logger;

    private readonly IEventAggregator.EventHandlerDelegate<T> _handler;

    private readonly SynchronizationContext? _context;

    private readonly Action _unsubscribeAction;

    /// <inheritdoc/>
    public SubscriptionOptions SubscriptionOptions { get; }

    /// <inheritdoc/>
    public bool IsDisposed { get; private set; }

    /// <inheritdoc/>
    public Type Type { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="Subscription{T}"/> class.
    /// </summary>
    /// <param name="logger">Logger that should receive.</param>
    /// <param name="handler">Callback that should be called upon publish.</param>
    /// <param name="options">Options to configure the behavior of this specific subscription.</param>
    /// <param name="context">Context that will be needed for specific thread selections in <paramref name="options"/>.</param>
    /// <param name="unsubscribeAction">Action that will be called when this subscription should not be called anymore.</param>
    public Subscription(
        ILogger logger,
        IEventAggregator.EventHandlerDelegate<T> handler,
        SubscriptionOptions? options,
        SynchronizationContext? context,
        Action unsubscribeAction)
    {
        Guard.IsNotNull(logger);
        Guard.IsNotNull(handler);
        Guard.IsNotNull(unsubscribeAction);

        if (options != null)
        {
            if (Enum.IsDefined(typeof(EventPriority), options.EventPriority) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.EventPriority, $"{nameof(options.EventPriority)} is not defined in {typeof(EventPriority)}");
            }

            if (Enum.IsDefined(typeof(ThreadTarget), options.ThreadTarget) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.ThreadTarget, $"{nameof(options.ThreadTarget)} is not defined in {typeof(ThreadTarget)}");
            }
        }

        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _handler = handler ?? throw new ArgumentNullException(nameof(handler));
        _context = context;
        _unsubscribeAction = unsubscribeAction ?? throw new ArgumentNullException(nameof(unsubscribeAction));

        SubscriptionOptions = options ?? new SubscriptionOptions();

        Type = typeof(T);

        ValidateSubscription();
    }

    /// <summary>
    /// Calls the saved handler in a certain context.
    /// </summary>
    /// <param name="eventInstance">Event instance that should be passed to a handler that contains certain information.</param>
    /// <exception cref="ObjectDisposedException"><see cref="Subscription{T}"/> has already been disposed of.</exception>
    /// <exception cref="InvalidOperationException"><see cref="SynchronizationContext"/> is null, but <see cref="ThreadTarget"/> was set to main thread.</exception>
    public void Invoke(IEvent eventInstance)
    {
        Guard.IsNotNull(eventInstance);
        if (eventInstance is not T instance)
        {
            throw new ArgumentException("Type of event is invalid.", nameof(eventInstance));
        }

        ObjectDisposedException.ThrowIf(IsDisposed, nameof(Subscription<>));

        var activityContext = Activity.Current?.Context;

        switch (SubscriptionOptions.ThreadTarget)
        {
            case ThreadTarget.PublisherThread:
                ExecuteSafely(instance, activityContext);

                break;

            case ThreadTarget.MainThread:
                if (_context == null)
                {
                    throw new
                        InvalidOperationException($"Could not invoke subscription on {nameof(ThreadTarget.MainThread)} without {nameof(SynchronizationContext)} set.");
                }

                _context.Post(_ => ExecuteSafely(instance, activityContext), null);

                break;

            case ThreadTarget.BackgroundThread:
                Task.Run(() => ExecuteSafely(instance, activityContext));

                break;

            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (IsDisposed)
        {
            ThrowHelper.ThrowObjectDisposedException(nameof(Subscription<T>));
        }

        _unsubscribeAction();

        GC.SuppressFinalize(this);

        IsDisposed = true;
    }

    private bool IsDataChangingEvent()
    {
        return Type.GetInterfaces().Contains(typeof(IDataChangingEvent));
    }

    private void ExecuteSafely(T eventInstance, ActivityContext? parentActivity)
    {
        var start = Stopwatch.GetTimestamp();

        using var activity = EventAggregatorDiagnostics.Source.StartActivity(
            ActivityKind.Internal,
            name: $"event {typeof(T).Name} process",
            parentContext: parentActivity ?? default,
            tags: new Dictionary<string, object?>
            {
                { EventAggregatorDiagnostics.TagEventType, typeof(T).Name },
                { EventAggregatorDiagnostics.TagSubscriberName, SubscriptionOptions.Name },
                { EventAggregatorDiagnostics.TagOptionEventPriority, SubscriptionOptions.EventPriority },
                { EventAggregatorDiagnostics.TagOptionIgnoreCancelled, SubscriptionOptions.IgnoreCancelled },
                { EventAggregatorDiagnostics.TagOptionThreadTarget, SubscriptionOptions.ThreadTarget },
            });

        try
        {
            _handler(eventInstance);
        }
        catch (OperationCanceledException)
        {
            // ignore
        }
        catch (Exception e)
        {
            activity?.SetStatus(ActivityStatusCode.Error, e.Message);
            activity?.AddException(e);

            _logger.LogError(EventAggregatorErrors.ErrorDuringSubscriptionExecution, e, "An error occured during {EventType} subscription", typeof(T));
        }
        finally
        {
            TagList tags = default;
            tags.Add(EventAggregatorDiagnostics.TagEventType, typeof(T).Name);
            tags.Add(EventAggregatorDiagnostics.TagSubscriberName, SubscriptionOptions.Name);

            EventAggregatorDiagnostics.SubscriberDuration.Record(Stopwatch.GetElapsedTime(start).TotalMilliseconds, tags);
        }
    }

    private void ValidateSubscription()
    {
        if (IsDataChangingEvent() && SubscriptionOptions.ThreadTarget != ThreadTarget.PublisherThread)
        {
            throw new InvalidOperationException($"This event implements {typeof(IDataChangingEvent)} and needs to run in the publishers thread to work.");
        }

        if (SubscriptionOptions.ThreadTarget == ThreadTarget.MainThread && _context == null)
        {
            throw new InvalidOperationException($"The {nameof(SynchronizationContext)} has to be set in order to use {nameof(ThreadTarget.MainThread)}");
        }
    }
}

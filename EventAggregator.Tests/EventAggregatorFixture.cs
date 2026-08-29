using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Shouldly;
using Micky5991.EventAggregator.Elements;
using Micky5991.EventAggregator.Interfaces;
using Micky5991.EventAggregator.Services;
using Micky5991.EventAggregator.Tests.TestClasses;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Micky5991.EventAggregator.Tests;

[TestClass]
public class EventAggregatorFixture
{

    private ILogger<IEventAggregator> _logger;

    private TestSynchronizationContext _synchronizationContext;

    private EventAggregatorService _eventAggregator;

    public TestContext TestContext { get; set; }

    [TestInitialize]
    public void Setup()
    {
        _logger = new NullLogger<IEventAggregator>();
        _synchronizationContext = new TestSynchronizationContext();

        _eventAggregator = new EventAggregatorService(_logger);
        _eventAggregator.SetMainThreadSynchronizationContext(_synchronizationContext);
    }

    [TestCleanup]
    public void Teardown()
    {
        _logger = null;
        _synchronizationContext = null;

        _eventAggregator = null;
    }

    [TestMethod]
    public void BuildEventAggregatorWorks()
    {
        _ = new EventAggregatorService(_logger);
    }

    [TestMethod]
    public void BuildEventAggregatorWithSubscriptionLoggerNullThrowsException()
    {
        Action act = () => _ = new EventAggregatorService(null!);

        act.ShouldThrow<ArgumentNullException>();
    }

    [TestMethod]
    public void SubscribeEventAggregatorWithoutSynchronizationContextThrowsException()
    {
        var aggregator = new EventAggregatorService(_logger);

        Action act = () => aggregator.Subscribe<TestEvent>(_ => {}, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.MainThread;
        });

        act.ShouldThrow<InvalidOperationException>().Message.ShouldContain(nameof(SynchronizationContext));
    }

    [TestMethod]
    [DataRow(ThreadTarget.BackgroundThread)]
    [DataRow(ThreadTarget.PublisherThread)]
    public void SubscribeEventWithTargetThatDoesntUseMainThreadContextWorks(ThreadTarget threadTarget)
    {
        var subscription = new EventAggregatorService(_logger)
            .Subscribe<TestEvent>(_ => {}, o =>
            {
                o.IgnoreCancelled = false;
                o.EventPriority = EventPriority.Normal;
                o.ThreadTarget = threadTarget;
            });

        subscription.ShouldNotBeNull();
    }

    [TestMethod]
    public void SubscribeEventWithTargetThatUsesMainThreadContextThrowsException()
    {
        Action act = () => new EventAggregatorService(_logger).Subscribe<TestEvent>(_ => {}, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.MainThread;
        });

        act.ShouldThrow<InvalidOperationException>().Message.ShouldContain(nameof(SynchronizationContext));
    }

    [TestMethod]
    public void SubscribeEventWithUnknownEventPriorityThrowsException()
    {
        Action act = () => _eventAggregator.Subscribe<TestEvent>(_ => { }, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = (EventPriority) int.MaxValue;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        act.ShouldThrow<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    public void SubscribeEventWithUnknownThreadTargetThrowsException()
    {
        Action act = () => _eventAggregator.Subscribe<TestEvent>(_ => { }, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = (ThreadTarget) int.MaxValue;
        });

        act.ShouldThrow<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    public void SubscribeWithNullAsHandlerThrowsException()
    {
        Action act = () => _eventAggregator.Subscribe<TestEvent>(null!, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        act.ShouldThrow<ArgumentNullException>();
    }

    [TestMethod]
    public void SubscribeWithNullAsAsyncHandlerThrowsException()
    {
        Action act = () => _eventAggregator.Subscribe<TestEvent>(null!, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        act.ShouldThrow<ArgumentNullException>();
    }

    [TestMethod]
    [DataRow(EventPriority.Lowest)]
    [DataRow(EventPriority.Low)]
    [DataRow(EventPriority.Normal)]
    [DataRow(EventPriority.High)]
    [DataRow(EventPriority.Highest)]
    [DataRow(EventPriority.Monitor)]
    public void EventPriorityWillBeSetInSubscription(EventPriority eventPriority)
    {
        var subscription = _eventAggregator.Subscribe<TestEvent>(_ => { }, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = eventPriority;
            o.ThreadTarget = ThreadTarget.MainThread;
        });

        subscription.ShouldNotBeNull();
        subscription.SubscriptionOptions.EventPriority.ShouldBe(eventPriority);
    }

    [TestMethod]
    [DataRow(ThreadTarget.MainThread)]
    [DataRow(ThreadTarget.BackgroundThread)]
    [DataRow(ThreadTarget.PublisherThread)]
    public void ThreadTargetWillBeSetInSubscription(ThreadTarget threadTarget)
    {
        var subscription = _eventAggregator.Subscribe<TestEvent>(_ => { }, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = threadTarget;
        });

        subscription.ShouldNotBeNull();
        subscription.SubscriptionOptions.ThreadTarget.ShouldBe(threadTarget);
    }

    [TestMethod]
    public void PublishingNullThrowsArgumentNullException()
    {
        Action act = () => _eventAggregator.Publish<TestEvent>(null!);

        act.ShouldThrow<ArgumentNullException>();
    }

    [TestMethod]
    public void PublishingEventPassesCorrectInstance()
    {
        TestEvent receivedEvent = null;
        var sentEvent = new TestEvent();

        _eventAggregator.Subscribe<TestEvent>(e => receivedEvent = e, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        _eventAggregator.Publish(sentEvent);

        receivedEvent.ShouldBeSameAs(sentEvent);
    }

    [TestMethod]
    public void SubscribeMultipleTimesToEventInvokesMultipleHandlers()
    {
        var calls = new List<int>();

        _eventAggregator.Subscribe<TestEvent>(_ => calls.Add(1), ConfigureSubscription);

        _eventAggregator.Subscribe<TestEvent>(_ => calls.Add(2), ConfigureSubscription);

        _eventAggregator.Subscribe<TestEvent>(_ => calls.Add(3), ConfigureSubscription);

        _eventAggregator.Publish(new TestEvent());

        calls.Count.ShouldBe(3);
        calls.ShouldContain(1);
        calls.ShouldContain(2);
        calls.ShouldContain(3);
        return;

        void ConfigureSubscription(SubscriptionOptions o)
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        }
    }

    [TestMethod]
    public void EventPriorityWillBeInvokedInCorrectOrder()
    {
        var calls = new List<int>();

        _eventAggregator
            .Subscribe<TestEvent>(_ => calls.Add(1), x => x.EventPriority = EventPriority.Lowest);

        _eventAggregator
            .Subscribe<TestEvent>(_ => calls.Add(2), x => x.EventPriority = EventPriority.Low);

        _eventAggregator
            .Subscribe<TestEvent>(_ => calls.Add(3), x => x.EventPriority = EventPriority.Normal);

        _eventAggregator
            .Subscribe<TestEvent>(_ => calls.Add(4), x => x.EventPriority = EventPriority.High);

        _eventAggregator
            .Subscribe<TestEvent>(_ => calls.Add(5), x => x.EventPriority = EventPriority.Highest);

        _eventAggregator
            .Subscribe<TestEvent>(_ => calls.Add(6), x => x.EventPriority = EventPriority.Monitor);

        _eventAggregator.Publish(new TestEvent());

        calls.ShouldBe(new[] { 1, 2, 3, 4, 5, 6 }, ignoreOrder: false);
    }

    [TestMethod]
    public void ThrowingExceptionInsideHandlerExecutesAllOtherHandlers()
    {
        var calls = new List<int>();

        _eventAggregator
            .Subscribe<TestEvent>(_ => calls.Add(1), x => x.EventPriority = EventPriority.Lowest);

        _eventAggregator
            .Subscribe<TestEvent>(_ => calls.Add(2), x => x.EventPriority = EventPriority.Low);

        _eventAggregator
            .Subscribe<TestEvent>(_ => throw new Exception("OMEGALUL"), x => x.EventPriority = EventPriority.Normal);

        _eventAggregator
            .Subscribe<TestEvent>(_ => calls.Add(3), x => x.EventPriority = EventPriority.High);

        Action act = () => _eventAggregator.Publish(new TestEvent());

        act.ShouldNotThrow();

        calls.ShouldBe(new[] { 1, 2, 3 }, ignoreOrder: false);
    }

    [TestMethod]
    public void PublishingOtherEventDoesNothing()
    {
        Action act = () => _eventAggregator.Publish(new OtherTestEvent());

        act.ShouldNotThrow();
    }

    [TestMethod]
    public void PublishingEventOnlyExecutesGivenEventHandlers()
    {
        var wrongCalled = false;
        var rightCalled = false;

        _eventAggregator.Subscribe<TestEvent>(_ => wrongCalled = true, ConfigureSubscription);
        _eventAggregator.Subscribe<OtherTestEvent>(_ => rightCalled = true, ConfigureSubscription);

        _eventAggregator.Publish(new OtherTestEvent());

        wrongCalled.ShouldBeFalse();
        rightCalled.ShouldBeTrue();

        return;

        void ConfigureSubscription(SubscriptionOptions o)
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        }
    }

    [TestMethod]
    public void UnsubscribingDisposesSubscription()
    {
        var subscription = Substitute.For<ISubscription>();

        _eventAggregator.Unsubscribe(subscription);

        subscription.Received(1).Dispose();
    }

    [TestMethod]
    public void PassingNullToUnsubscribeThrowsException()
    {
        var act = () => _eventAggregator.Unsubscribe(null!);

        act.ShouldThrow<ArgumentNullException>();
    }

    [TestMethod]
    public void DisposingCreatedSubscriptionUnsubscribesFromAggregator()
    {
        var calledAmount = 0;

        var subscription = _eventAggregator.Subscribe<TestEvent>(_ => calledAmount++, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        _eventAggregator.Publish(new TestEvent());

        subscription.Dispose();

        _eventAggregator.Publish(new TestEvent());

        subscription.IsDisposed.ShouldBeTrue();
        calledAmount.ShouldBe(1);
    }

    [TestMethod]
    public void PublishingEventWithNoIgnoreCancelledWillBeExecuted()
    {
        var calledAmount = 0;

        _eventAggregator.Subscribe<CancellableEvent>(_ => calledAmount++, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        _eventAggregator.Publish(new CancellableEvent());

        calledAmount.ShouldBe(1);
    }

    [TestMethod]
    public void PublishingCancellableEventAndIgnoreWithoutActualCancellingWillStillExecute()
    {
        var calledAmount = 0;

        _eventAggregator.Subscribe<CancellableEvent>(_ => calledAmount++, o =>
        {
            o.IgnoreCancelled = true;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        _eventAggregator.Publish(new CancellableEvent());

        calledAmount.ShouldBe(1);
    }

    [TestMethod]
    public void PublishingCancelledCancellableEventWillIgnoreHandlersThatMarkedSo()
    {
        var wrongCalledAmount = 0;

        _eventAggregator.Subscribe<CancellableEvent>(e => e.Cancelled = true, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Low;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        _eventAggregator.Subscribe<CancellableEvent>(_ => wrongCalledAmount++, o =>
        {
            o.IgnoreCancelled = true;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        var cancelledEvent = _eventAggregator.Publish(new CancellableEvent());

        cancelledEvent.Cancelled.ShouldBeTrue();

        wrongCalledAmount.ShouldBe(0);
    }

    [TestMethod]
    public void HigherEventPriorityCancellableEventWillHaveNoEffectOnLowerPriority()
    {
        var correctCalledAmount = 0;

        _eventAggregator.Subscribe<CancellableEvent>(e => e.Cancelled = true, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.High;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        _eventAggregator.Subscribe<CancellableEvent>(_ => correctCalledAmount++, o =>
        {
            o.IgnoreCancelled = true;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        var cancelledEvent = _eventAggregator.Publish(new CancellableEvent());

        cancelledEvent.Cancelled.ShouldBeTrue();

        correctCalledAmount.ShouldBe(1);
    }

    [TestMethod]
    public void RemovingSubscriptionDuringEventHandlerWillSkipEvent()
    {
        var wrongCalledAmount = 0;

        var subscription = _eventAggregator.Subscribe<TestEvent>(_ => wrongCalledAmount++, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.High;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        _eventAggregator.Subscribe<TestEvent>(_ => subscription.Dispose(), o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        _eventAggregator.Publish(new TestEvent());

        wrongCalledAmount.ShouldBe(0);
    }

    [TestMethod]
    [SuppressMessage("ReSharper", "AccessToModifiedClosure")]
    public void DisposingEventInsideSameHandlerRemovesForFurtherPublishes()
    {
        var wasDisposed = false;
        var calledAmount = 0;
        ISubscription subscription = null;

        subscription = _eventAggregator.Subscribe<TestEvent>(
            _ =>
            {
                calledAmount++;

                if (subscription != null)
                {
                    wasDisposed = true;
                    subscription.Dispose();
                }
            },
            o =>
            {
                o.IgnoreCancelled = false;
                o.EventPriority = EventPriority.Normal;
                o.ThreadTarget = ThreadTarget.PublisherThread;
            });

        _eventAggregator.Publish(new TestEvent());
        _eventAggregator.Publish(new TestEvent());

        calledAmount.ShouldBe(1);
        wasDisposed.ShouldBeTrue();
    }

    [TestMethod]
    public void SubscribingToEventInsideHandlerWillPublishForNextEvent()
    {
        var calledAmount = 0;
        var innerCalledAmount = 0;

        _eventAggregator.Subscribe<TestEvent>(
            _ =>
            {
                calledAmount++;

                _eventAggregator.Subscribe<TestEvent>(_ => innerCalledAmount++, ConfigureSubscription);
            },
            ConfigureSubscription);

        _eventAggregator.Publish(new TestEvent());
        _eventAggregator.Publish(new TestEvent());

        calledAmount.ShouldBe(2);
        innerCalledAmount.ShouldBe(1);
        return;

        void ConfigureSubscription(SubscriptionOptions o)
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        }
    }

    [TestMethod]
    [DataRow(ThreadTarget.BackgroundThread)]
    [DataRow(ThreadTarget.MainThread)]
    public void SubscribingToDataChangingEventInWrongThreadTargetThrowsException(ThreadTarget threadTarget)
    {
        Action act = () => _eventAggregator.Subscribe<DataChangingEvent>(_ => { }, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = threadTarget;
        });

        act.ShouldThrow<InvalidOperationException>().Message.ShouldContain(nameof(IDataChangingEvent));
    }

    [TestMethod]
    public void PublishEventWithDifferentCompileTimeTypeDispatchesRightSubscription()
    {
        IEvent eventData = new TestEvent();
        var calledAmount = 0;

        _eventAggregator.Subscribe<TestEvent>(_ => calledAmount++, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        _eventAggregator.Publish(eventData);

        calledAmount.ShouldBe(1);
    }

    [TestMethod]
    public void SubscribingToAsyncEventWillReturnCorrectly()
    {
        var subscription = _eventAggregator.Subscribe<TestEvent>(_ => Task.CompletedTask, o =>
        {
            o.IgnoreCancelled = false;
            o.EventPriority = EventPriority.Normal;
            o.ThreadTarget = ThreadTarget.PublisherThread;
        });

        subscription.IsDisposed.ShouldBeFalse();
        subscription.SubscriptionOptions.EventPriority.ShouldBe(EventPriority.Normal);
        subscription.SubscriptionOptions.IgnoreCancelled.ShouldBeFalse();
        subscription.SubscriptionOptions.ThreadTarget.ShouldBe(ThreadTarget.PublisherThread);

        subscription.ShouldNotBeNull();
        subscription.ShouldBeAssignableTo<ISubscription>();
    }

    [TestMethod]
    public async Task AsyncSubscriptionHandlerWillBeTriggered()
    {
        var calledAmount = 0;

        _eventAggregator.Subscribe<TestEvent>(
            _ =>
            {
                calledAmount++;

                return Task.CompletedTask;
            },
            o =>
            {
                o.IgnoreCancelled = false;
                o.EventPriority = EventPriority.Normal;
                o.ThreadTarget = ThreadTarget.PublisherThread;
            });

        _eventAggregator.Publish(new TestEvent());

        await Task.Delay(TimeSpan.FromSeconds(1), TestContext.CancellationToken);

        calledAmount.ShouldBe(1);
    }
}

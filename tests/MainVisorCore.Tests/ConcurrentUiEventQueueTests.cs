using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MainVisorCore.DefineLayer;
using MainVisorCore.RuntimeLayer;
using Xunit;

namespace MainVisorCore.Tests;

public sealed class ConcurrentUiEventQueueTests
{
    [Fact]
    public async Task Subscribe_DequeuesByStrictPriority()
    {
        var queue = new ConcurrentUiEventQueue(new UiEventQueueSettings(3, 3, 3));
        queue.Enqueue(new UiNotificationEvent("low"), UiEventPriority.Low);
        queue.Enqueue(new UiNotificationEvent("middle"), UiEventPriority.Middle);
        queue.Enqueue(new UiNotificationEvent("high"), UiEventPriority.High);
        queue.Complete();

        var events = await CollectEventsAsync(queue);

        Assert.Equal(["high", "middle", "low"], events.Select(message => ((UiNotificationEvent)message).Message));
    }

    [Fact]
    public async Task Enqueue_WhenFullDropsOldestWithinEachPriorityQueue()
    {
        var queue = new ConcurrentUiEventQueue(new UiEventQueueSettings(2, 1, 2));
        queue.Enqueue(new UiNotificationEvent("high-1"), UiEventPriority.High);
        queue.Enqueue(new UiNotificationEvent("high-2"), UiEventPriority.High);
        queue.Enqueue(new UiNotificationEvent("high-3"), UiEventPriority.High);
        queue.Enqueue(new UiNotificationEvent("middle-1"), UiEventPriority.Middle);
        queue.Enqueue(new UiNotificationEvent("middle-2"), UiEventPriority.Middle);
        queue.Enqueue(new UiNotificationEvent("low-1"), UiEventPriority.Low);
        queue.Enqueue(new UiNotificationEvent("low-2"), UiEventPriority.Low);
        queue.Enqueue(new UiNotificationEvent("low-3"), UiEventPriority.Low);
        queue.Complete();

        var events = await CollectEventsAsync(queue);

        Assert.Equal(
            ["high-2", "high-3", "middle-2", "low-2", "low-3"],
            events.Select(message => ((UiNotificationEvent)message).Message));
    }

    [Fact]
    public async Task Subscribers_CompeteForEachEvent()
    {
        var queue = new ConcurrentUiEventQueue(new UiEventQueueSettings(2, 2, 2));
        using var cancellationTokenSource = new CancellationTokenSource();
        await using var firstSubscriber = queue.Subscribe(cancellationTokenSource.Token).GetAsyncEnumerator();
        await using var secondSubscriber = queue.Subscribe(cancellationTokenSource.Token).GetAsyncEnumerator();

        var firstRead = firstSubscriber.MoveNextAsync().AsTask();
        var secondRead = secondSubscriber.MoveNextAsync().AsTask();
        var expectedEvent = new UiNotificationEvent("single delivery");
        queue.Enqueue(expectedEvent, UiEventPriority.High);

        var receivedRead = await Task.WhenAny(firstRead, secondRead);

        Assert.True(await receivedRead);
        var receivedEvent = receivedRead == firstRead
            ? firstSubscriber.Current
            : secondSubscriber.Current;
        var waitingRead = receivedRead == firstRead ? secondRead : firstRead;

        Assert.Same(expectedEvent, receivedEvent);

        cancellationTokenSource.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await waitingRead);
    }

    [Fact]
    public async Task Complete_DrainsBufferedEventsAndStopsSubscribers()
    {
        var queue = new ConcurrentUiEventQueue(new UiEventQueueSettings(2, 2, 2));
        queue.Enqueue(new UiNotificationEvent("buffered"), UiEventPriority.Middle);
        queue.Complete();

        var events = await CollectEventsAsync(queue);

        Assert.Single(events);
        Assert.Equal("buffered", Assert.IsType<UiNotificationEvent>(events[0]).Message);
    }

    [Fact]
    public async Task ConcurrentProducers_PreserveEveryEventWithinCapacity()
    {
        const int producerCount = 4;
        const int eventsPerProducer = 250;
        var queue = new ConcurrentUiEventQueue(
            new UiEventQueueSettings(producerCount * eventsPerProducer, 1, 1));

        await Task.WhenAll(Enumerable.Range(0, producerCount).Select(producer => Task.Run(() =>
        {
            for (var eventIndex = 0; eventIndex < eventsPerProducer; eventIndex++)
            {
                queue.Enqueue(
                    new UiNotificationEvent($"{producer}:{eventIndex}"),
                    UiEventPriority.High);
            }
        })));
        queue.Complete();

        var events = await CollectEventsAsync(queue);

        Assert.Equal(producerCount * eventsPerProducer, events.Count);
        Assert.Equal(
            events.Count,
            events.Select(message => ((UiNotificationEvent)message).Message).Distinct().Count());
    }

    [Fact]
    public void Constructor_RejectsNonPositiveCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ConcurrentUiEventQueue(new UiEventQueueSettings(0, 1, 1)));
    }

    private static async Task<List<UiEvent>> CollectEventsAsync(IUiEventQueueConsumer consumer)
    {
        var events = new List<UiEvent>();
        await foreach (var uiEvent in consumer.Subscribe())
        {
            events.Add(uiEvent);
        }

        return events;
    }
}

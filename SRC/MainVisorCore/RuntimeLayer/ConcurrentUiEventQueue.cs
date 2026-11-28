using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using MainVisorCore.DefineLayer;

namespace MainVisorCore.RuntimeLayer;

public sealed class ConcurrentUiEventQueue : IUiEventQueueProducer, IUiEventQueueConsumer
{
    private readonly object _gate = new();
    private readonly Queue<UiEvent>[] _queues = [new(), new(), new()];
    private readonly int[] _capacities;
    private TaskCompletionSource _itemsAvailable = CreateSignal();
    private int _count;
    private bool _isCompleted;

    public ConcurrentUiEventQueue(UiEventQueueSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _capacities =
        [
            ValidateCapacity(settings.HighCapacity, nameof(settings.HighCapacity)),
            ValidateCapacity(settings.MiddleCapacity, nameof(settings.MiddleCapacity)),
            ValidateCapacity(settings.LowCapacity, nameof(settings.LowCapacity))
        ];
    }

    public void Enqueue(UiEvent uiEvent, UiEventPriority priority)
    {
        ArgumentNullException.ThrowIfNull(uiEvent);

        var queueIndex = GetQueueIndex(priority);
        lock (_gate)
        {
            if (_isCompleted)
            {
                throw new InvalidOperationException("The UI event queue is no longer accepting events.");
            }

            var queue = _queues[queueIndex];
            if (queue.Count == _capacities[queueIndex])
            {
                queue.Dequeue();
            }
            else
            {
                _count++;
            }

            queue.Enqueue(uiEvent);
            _itemsAvailable.TrySetResult();
        }
    }

    public async IAsyncEnumerable<UiEvent> Subscribe(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            UiEvent? uiEvent;
            bool isCompleted;
            Task waitTask;

            lock (_gate)
            {
                uiEvent = DequeueNext();
                if (uiEvent is not null)
                {
                    _count--;
                    if (_count == 0)
                    {
                        _itemsAvailable = CreateSignal();
                    }

                    isCompleted = false;
                    waitTask = Task.CompletedTask;
                }
                else
                {
                    isCompleted = _isCompleted;
                    waitTask = _itemsAvailable.Task;
                }
            }

            if (uiEvent is not null)
            {
                yield return uiEvent;
                continue;
            }

            if (isCompleted)
            {
                yield break;
            }

            await waitTask.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public void Complete()
    {
        lock (_gate)
        {
            if (_isCompleted)
            {
                return;
            }

            _isCompleted = true;
            _itemsAvailable.TrySetResult();
        }
    }

    private UiEvent? DequeueNext()
    {
        foreach (var queue in _queues)
        {
            if (queue.TryDequeue(out var uiEvent))
            {
                return uiEvent;
            }
        }

        return null;
    }

    private static int GetQueueIndex(UiEventPriority priority) => priority switch
    {
        UiEventPriority.High => 0,
        UiEventPriority.Middle => 1,
        UiEventPriority.Low => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, "Unknown UI event priority.")
    };

    private static int ValidateCapacity(int capacity, string parameterName)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, capacity, "Queue capacity must be positive.");
        }

        return capacity;
    }

    private static TaskCompletionSource CreateSignal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}

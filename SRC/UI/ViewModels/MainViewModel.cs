using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using MainVisorCore.DefineLayer;
using MainVisorCore.RuntimeLayer;

namespace RadialHelix.ViewModels;

public partial class MainViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly CancellationTokenSource _eventSubscriptionCancellation = new();
    private readonly Task _eventSubscription;

    [ObservableProperty]
    public partial string Greeting { get; set; } = "Welcome to Avalonia!";

    public MainViewModel()
    {
        _eventSubscription = Task.CompletedTask;
    }

    public MainViewModel(IUiEventQueueConsumer uiEventQueueConsumer)
    {
        ArgumentNullException.ThrowIfNull(uiEventQueueConsumer);
        _eventSubscription = ConsumeUiEventsAsync(uiEventQueueConsumer, _eventSubscriptionCancellation.Token);
    }

    public async ValueTask DisposeAsync()
    {
        _eventSubscriptionCancellation.Cancel();
        try
        {
            await _eventSubscription;
        }
        catch (OperationCanceledException) when (_eventSubscriptionCancellation.IsCancellationRequested)
        {
        }
        finally
        {
            _eventSubscriptionCancellation.Dispose();
        }
    }

    private async Task ConsumeUiEventsAsync(
        IUiEventQueueConsumer uiEventQueueConsumer,
        CancellationToken cancellationToken)
    {
        await foreach (var uiEvent in uiEventQueueConsumer.Subscribe(cancellationToken))
        {
            switch (uiEvent)
            {
                case UiNotificationEvent notification:
                    await Dispatcher.UIThread.InvokeAsync(() => Greeting = notification.Message);
                    break;
                default:
                    throw new NotSupportedException(
                        $"No UI handler is registered for event type '{uiEvent.GetType().FullName}'.");
            }
        }
    }
}

using System;
using System.Threading.Tasks;
using MainVisorCore.DefineLayer;

namespace MainVisorCore.RuntimeLayer;

internal sealed class VisorCoreRuntime : IDisposable
{
    private readonly LogMailbox _mailbox = new();
    private readonly ConcurrentUiEventQueue _uiEventQueue;
    private readonly Task _mailboxReceiver;

    public VisorCoreRuntime(UiEventQueueSettings uiEventQueueSettings)
    {
        _uiEventQueue = new ConcurrentUiEventQueue(uiEventQueueSettings);
        _mailboxReceiver = _mailbox.ReceiveAsync();
    }

    public IMailboxSender Mailbox => _mailbox;

    public IUiEventQueueProducer UiEventProducer => _uiEventQueue;

    public IUiEventQueueConsumer UiEventConsumer => _uiEventQueue;

    public void Dispose()
    {
        _uiEventQueue.Complete();
        _mailbox.Complete();
        _mailboxReceiver.GetAwaiter().GetResult();
    }
}

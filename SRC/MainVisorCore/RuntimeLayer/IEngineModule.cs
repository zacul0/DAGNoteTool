namespace MainVisorCore.RuntimeLayer;

public interface IEngineModule
{
    void Start(IMailboxSender mailboxSender, IUiEventQueueProducer uiEventQueueProducer);
}

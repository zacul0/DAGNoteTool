namespace MainVisorCore.RuntimeLayer;

public interface IUiModule
{
    void Start(
        string[] args,
        IMailboxSender mailboxSender,
        IUiEventQueueConsumer uiEventQueueConsumer);
}

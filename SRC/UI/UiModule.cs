using MainVisorCore;
using MainVisorCore.DefineLayer;
using MainVisorCore.RuntimeLayer;

namespace UI;

public sealed class UiModule : IUiModule
{
    public void Start(
        string[] args,
        IMailboxSender logger,
        IUiEventQueueConsumer uiEventQueueConsumer)
    {
        logger.Information(
            "UI",
            CoreMailboxLogLevel.Information,
            "UI module started");

        AvaloniaUiHost.Start(args, uiEventQueueConsumer);
    }
}

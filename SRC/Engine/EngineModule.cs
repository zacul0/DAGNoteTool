using MainVisorCore;
using MainVisorCore.DefineLayer;
using MainVisorCore.RuntimeLayer;

namespace Engine;

public sealed class EngineModule : IEngineModule
{
    public void Start(IMailboxSender logger, IUiEventQueueProducer uiEventQueueProducer)
    {
        logger.Information(
            "Engine",
            CoreMailboxLogLevel.Information,
            "Engine module starting");

        uiEventQueueProducer.Enqueue(
            new UiNotificationEvent("Engine module started"),
            UiEventPriority.Middle);
    }
}

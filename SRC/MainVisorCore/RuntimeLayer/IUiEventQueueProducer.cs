using MainVisorCore.DefineLayer;

namespace MainVisorCore.RuntimeLayer;

public interface IUiEventQueueProducer
{
    void Enqueue(UiEvent uiEvent, UiEventPriority priority);
}

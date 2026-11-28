using System.Collections.Generic;
using System.Threading;
using MainVisorCore.DefineLayer;

namespace MainVisorCore.RuntimeLayer;

public interface IUiEventQueueConsumer
{
    IAsyncEnumerable<UiEvent> Subscribe(CancellationToken cancellationToken = default);
}

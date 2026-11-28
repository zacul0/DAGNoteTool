namespace MainVisorCore.DefineLayer;

public sealed record UiEventQueueSettings(
    int HighCapacity = 3000,
    int MiddleCapacity = 3000,
    int LowCapacity = 3000);

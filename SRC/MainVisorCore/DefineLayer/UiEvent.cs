namespace MainVisorCore.DefineLayer;

public abstract record UiEvent;

public sealed record UiNotificationEvent(string Message) : UiEvent;

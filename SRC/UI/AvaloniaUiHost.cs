using Avalonia;
using System;
using MainVisorCore.RuntimeLayer;
using RadialHelix;

namespace UI;

public static class AvaloniaUiHost
{
    public static void Start(string[] args, IUiEventQueueConsumer uiEventQueueConsumer) =>
        BuildAvaloniaApp(uiEventQueueConsumer)
        .StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp(IUiEventQueueConsumer uiEventQueueConsumer)
        => AppBuilder.Configure(() => new App(uiEventQueueConsumer))
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}

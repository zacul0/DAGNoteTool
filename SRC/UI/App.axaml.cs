using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MainVisorCore.RuntimeLayer;
using RadialHelix.ViewModels;
using RadialHelix.Views;

namespace RadialHelix;

public partial class App : Application
{
    private readonly IUiEventQueueConsumer? _uiEventQueueConsumer;

    public App()
    {
    }

    public App(IUiEventQueueConsumer uiEventQueueConsumer)
    {
        ArgumentNullException.ThrowIfNull(uiEventQueueConsumer);
        _uiEventQueueConsumer = uiEventQueueConsumer;
    }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(
                    _uiEventQueueConsumer
                    ?? throw new InvalidOperationException("The UI event queue consumer was not configured.")),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
using System;
using Avalonia.Controls;
using RadialHelix.ViewModels;

namespace RadialHelix.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Closed += OnClosed;
    }

    private async void OnClosed(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            await viewModel.DisposeAsync();
        }
    }
}
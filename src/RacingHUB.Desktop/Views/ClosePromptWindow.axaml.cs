using Avalonia.Controls;
using Avalonia.Interactivity;
using RacingHUB.Core.Models;

namespace RacingHUB.Desktop.Views;

public sealed record ClosePromptResult(AppCloseBehavior? ChosenBehavior, bool RememberChoice);

public partial class ClosePromptWindow : Window
{
    public ClosePromptWindow()
    {
        InitializeComponent();
    }

    private void OnMinimizeClicked(object? sender, RoutedEventArgs e)
    {
        Close(new ClosePromptResult(AppCloseBehavior.MinimizeToTray, RememberCheckBox.IsChecked == true));
    }

    private void OnExitClicked(object? sender, RoutedEventArgs e)
    {
        Close(new ClosePromptResult(AppCloseBehavior.ExitApplication, RememberCheckBox.IsChecked == true));
    }

    private void OnCancelClicked(object? sender, RoutedEventArgs e)
    {
        Close(new ClosePromptResult(null, false));
    }
}

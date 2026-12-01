using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using RacingHUB.Desktop.ViewModels;

namespace RacingHUB.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OnAddAppClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
        {
            return;
        }

        string? localPath = await PickExecutableAsync("Selecciona el ejecutable de la app (.exe)");
        if (!string.IsNullOrWhiteSpace(localPath))
        {
            vm.AddCompanionApp(localPath);
        }
    }

    private async void OnAddGameClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
        {
            return;
        }

        string? localPath = await PickExecutableAsync("Selecciona el ejecutable del juego (.exe)");
        if (!string.IsNullOrWhiteSpace(localPath))
        {
            vm.AddCustomSimulator(localPath);
        }
    }

    private async Task<string?> PickExecutableAsync(string title)
    {
        IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Aplicaciones")
                {
                    Patterns = ["*.exe", "*.bat", "*.cmd", "*"]
                }
            ]
        });

        return files.FirstOrDefault()?.TryGetLocalPath();
    }
}
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using RacingHUB.Desktop.ViewModels;

namespace RacingHUB.Desktop.Views;

public partial class MainWindow : Window
{
    private SimulatorItemViewModel? _draggedSimulator;
    private bool _hasReorderedSimulators;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnSimulatorDragHandlePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is not MainViewModel ||
            sender is not Control handle ||
            handle.DataContext is not SimulatorItemViewModel sim ||
            !e.GetCurrentPoint(handle).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _draggedSimulator = sim;
        _hasReorderedSimulators = false;
        sim.IsDragging = true;
        e.Pointer.Capture(handle);
        e.Handled = true;
    }

    private void OnSimulatorDragHandlePointerMoved(object? sender, PointerEventArgs e)
    {
        if (_draggedSimulator is null || DataContext is not MainViewModel vm)
        {
            return;
        }

        int currentIndex = vm.Simulators.IndexOf(_draggedSimulator);
        if (currentIndex < 0)
        {
            return;
        }

        double pointerY = e.GetPosition(SimulatorsListBox).Y;

        if (currentIndex > 0 && TryGetItemMidpointY(currentIndex - 1, out double prevMidY) && pointerY < prevMidY)
        {
            vm.MoveSimulator(currentIndex, currentIndex - 1);
            _hasReorderedSimulators = true;
            return;
        }

        if (currentIndex < vm.Simulators.Count - 1 && TryGetItemMidpointY(currentIndex + 1, out double nextMidY) && pointerY > nextMidY)
        {
            vm.MoveSimulator(currentIndex, currentIndex + 1);
            _hasReorderedSimulators = true;
        }
    }

    private void OnSimulatorDragHandlePointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        FinishSimulatorDrag(e.Pointer);
    }

    private void OnSimulatorDragHandlePointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        FinishSimulatorDrag(e.Pointer);
    }

    private void FinishSimulatorDrag(IPointer pointer)
    {
        if (_draggedSimulator is null)
        {
            return;
        }

        _draggedSimulator.IsDragging = false;
        _draggedSimulator = null;

        if (pointer.Captured is not null)
        {
            pointer.Capture(null);
        }

        if (_hasReorderedSimulators && DataContext is MainViewModel vm)
        {
            _hasReorderedSimulators = false;
            vm.CommitSimulatorOrder();
        }
    }

    private bool TryGetItemMidpointY(int index, out double midpointY)
    {
        Control? container = SimulatorsListBox.ContainerFromIndex(index);
        if (container is null)
        {
            midpointY = 0;
            return false;
        }

        Point? translated = container.TranslatePoint(new Point(0, container.Bounds.Height * 0.5), SimulatorsListBox);
        if (translated is null)
        {
            midpointY = 0;
            return false;
        }

        midpointY = translated.Value.Y;
        return true;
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
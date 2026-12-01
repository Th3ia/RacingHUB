using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using RacingHUB.Core.Models;
using RacingHUB.Desktop.Services;

namespace RacingHUB.Desktop.ViewModels;

/// <summary>
/// ViewModel representing a companion app (Fanatec, SimHub, Overlay...) with per-simulator selection
/// and per-app behavior settings (background launch and force-terminate on close).
/// </summary>
public sealed partial class CompanionAppItemViewModel : ViewModelBase
{
    private readonly Action<Guid, bool> _onSelectionToggled;
    private readonly Action _onSettingsChanged;
    private bool _suppressNotification;

    public CompanionAppItemViewModel(
        CompanionApp model,
        Action<Guid, bool> onSelectionToggled,
        Action onSettingsChanged)
    {
        Model = model;
        _onSelectionToggled = onSelectionToggled;
        _onSettingsChanged = onSettingsChanged;
        _startMinimized = model.StartMinimized;
        _forceKillOnClose = model.ForceKillOnClose;
        AppIcon = WindowsAppIconLoader.TryLoadIcon(model.ExecutablePath);
    }

    public CompanionApp Model { get; }

    public Guid Id => Model.Id;

    public string Name => Model.Name;

    public string ExecutablePath => Model.ExecutablePath;

    public string ProcessName => Model.GetEffectiveProcessName();

    public Bitmap? AppIcon { get; }

    public bool HasNativeIcon => AppIcon is not null;

    public bool UseMonogramFallback => AppIcon is null;

    public string Monogram =>
        Name.Length >= 2 ? Name[..2].ToUpperInvariant() : Name.ToUpperInvariant();

    [ObservableProperty]
    private bool _isSelectedForSimulator;

    [ObservableProperty]
    private bool _startMinimized;

    [ObservableProperty]
    private bool _forceKillOnClose;

    public void SetSelectionSilently(bool isSelected)
    {
        _suppressNotification = true;
        IsSelectedForSimulator = isSelected;
        _suppressNotification = false;
    }

    partial void OnIsSelectedForSimulatorChanged(bool value)
    {
        if (_suppressNotification)
        {
            return;
        }

        _onSelectionToggled(Id, value);
    }

    partial void OnStartMinimizedChanged(bool value)
    {
        Model.StartMinimized = value;
        _onSettingsChanged();
    }

    partial void OnForceKillOnCloseChanged(bool value)
    {
        Model.ForceKillOnClose = value;
        _onSettingsChanged();
    }
}

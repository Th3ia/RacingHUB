using CommunityToolkit.Mvvm.ComponentModel;
using RacingHUB.Core.Models;

namespace RacingHUB.Desktop.ViewModels;

/// <summary>
/// ViewModel representing a simulator entry in the left sidebar and its profile options.
/// </summary>
public sealed partial class SimulatorItemViewModel : ViewModelBase
{
    private readonly Action _onChanged;

    public SimulatorItemViewModel(SimulatorProfile model, Action onChanged)
    {
        Model = model;
        _onChanged = onChanged;
        _isEnabled = model.IsEnabled;
        _closeAppsOnExit = model.CloseAppsOnExit;
    }

    public SimulatorProfile Model { get; }

    public string Id => Model.Id;

    public string DisplayName => Model.DisplayName;

    public string ProcessSummary => string.Join(", ", Model.ProcessNames.Select(p => $"{p}.exe"));

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    private bool _closeAppsOnExit;

    [ObservableProperty]
    private bool _isDetectedRunning;

    [ObservableProperty]
    private int _linkedAppsCount;

    [ObservableProperty]
    private bool _isDragging;

    public string StatusBadgeText => IsDetectedRunning ? "En ejecución" : "En espera";

    partial void OnIsEnabledChanged(bool value)
    {
        Model.IsEnabled = value;
        _onChanged();
    }

    partial void OnCloseAppsOnExitChanged(bool value)
    {
        Model.CloseAppsOnExit = value;
        _onChanged();
    }

    partial void OnIsDetectedRunningChanged(bool value)
    {
        OnPropertyChanged(nameof(StatusBadgeText));
    }

    public void RefreshLinkedAppsCount()
    {
        LinkedAppsCount = Model.EnabledAppIds.Count;
    }
}

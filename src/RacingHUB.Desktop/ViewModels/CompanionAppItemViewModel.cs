using CommunityToolkit.Mvvm.ComponentModel;
using RacingHUB.Core.Models;

namespace RacingHUB.Desktop.ViewModels;

/// <summary>
/// ViewModel representing a companion app (Fanatec, SimHub, Overlay...) and whether
/// it is checked for the currently selected simulator.
/// </summary>
public sealed partial class CompanionAppItemViewModel : ViewModelBase
{
    private readonly Action<Guid, bool> _onSelectionToggled;
    private bool _suppressNotification;

    public CompanionAppItemViewModel(CompanionApp model, Action<Guid, bool> onSelectionToggled)
    {
        Model = model;
        _onSelectionToggled = onSelectionToggled;
    }

    public CompanionApp Model { get; }

    public Guid Id => Model.Id;

    public string Name => Model.Name;

    public string ExecutablePath => Model.ExecutablePath;

    public string ProcessName => Model.GetEffectiveProcessName();

    [ObservableProperty]
    private bool _isSelectedForSimulator;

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
}

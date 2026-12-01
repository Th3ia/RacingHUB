using Avalonia.Media;
using Avalonia.Media.Imaging;
using RacingHUB.Core.Models;
using RacingHUB.Desktop.Services;

namespace RacingHUB.Desktop.ViewModels;

/// <summary>
/// ViewModel for a discovered sim-racing app shown as a 1-click suggestion chip/card with its icon.
/// </summary>
public sealed class SuggestedAppItemViewModel : ViewModelBase
{
    public SuggestedAppItemViewModel(DiscoveredApp model)
    {
        Model = model;
        AppIcon = WindowsAppIconLoader.TryLoadIcon(model.ExecutablePath);
        AccentBrush = SolidColorBrush.Parse(model.AccentColor);
    }

    public DiscoveredApp Model { get; }

    public string Key => Model.Key;

    public string DisplayName => Model.DisplayName;

    public string ExecutablePath => Model.ExecutablePath;

    public string Category => Model.Category;

    public string Monogram => Model.Monogram;

    public IBrush AccentBrush { get; }

    public Bitmap? AppIcon { get; }

    public bool HasNativeIcon => AppIcon is not null;

    public bool UseMonogramFallback => AppIcon is null;
}

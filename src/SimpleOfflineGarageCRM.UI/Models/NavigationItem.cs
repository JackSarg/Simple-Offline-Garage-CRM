using MaterialDesignThemes.Wpf;

namespace SimpleOfflineGarageCRM.UI.Models;

/// <summary>
/// Represents a single item in the left navigation sidebar.
/// </summary>
public class NavigationItem
{
    public string Title { get; }
    public PackIconKind Icon { get; }
    public Type ViewModelType { get; }

    public NavigationItem(string title, PackIconKind icon, Type viewModelType)
    {
        Title = title;
        Icon = icon;
        ViewModelType = viewModelType;
    }
}

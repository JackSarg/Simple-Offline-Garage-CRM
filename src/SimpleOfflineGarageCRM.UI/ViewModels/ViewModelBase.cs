using CommunityToolkit.Mvvm.ComponentModel;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// Base class for all ViewModels in this application.
/// Inherits ObservableObject from CommunityToolkit.Mvvm which provides
/// INotifyPropertyChanged and INotifyPropertyChanging via source generators.
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
}

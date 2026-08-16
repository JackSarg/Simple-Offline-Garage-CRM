namespace SimpleOfflineGarageCRM.Application.Interfaces;

/// <summary>
/// Navigates between top-level pages of the application.
/// Implementation lives in the UI layer; this interface keeps Application
/// layer free of any UI or WPF dependencies.
/// </summary>
public interface INavigationService
{
    void NavigateTo<TViewModel>() where TViewModel : class;
    void NavigateTo<TViewModel>(Action<TViewModel> initialise) where TViewModel : class;
    void NavigateTo(Type viewModelType);
}

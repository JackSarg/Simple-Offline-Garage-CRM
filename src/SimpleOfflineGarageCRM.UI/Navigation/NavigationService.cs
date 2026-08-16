using CommunityToolkit.Mvvm.Messaging;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.UI.Messages;
using SimpleOfflineGarageCRM.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace SimpleOfflineGarageCRM.UI.Navigation;

/// <summary>
/// Resolves the requested ViewModel from the DI container and publishes
/// a NavigationMessage so that MainWindowViewModel can update CurrentViewModel.
/// 
/// Using WeakReferenceMessenger decouples NavigationService from MainWindowViewModel —
/// neither needs a direct reference to the other.
/// </summary>
public class NavigationService : INavigationService
{
    private readonly IServiceProvider _serviceProvider;

    public NavigationService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public void NavigateTo<TViewModel>() where TViewModel : class
        => NavigateTo(typeof(TViewModel));

    public void NavigateTo<TViewModel>(Action<TViewModel> initialise) where TViewModel : class
    {
        var vm = _serviceProvider.GetRequiredService<TViewModel>();
        initialise(vm);
        WeakReferenceMessenger.Default.Send(new NavigationMessage((ViewModelBase)(object)vm));
    }

    public void NavigateTo(Type viewModelType)
    {
        var vm = (ViewModelBase)_serviceProvider.GetRequiredService(viewModelType);
        WeakReferenceMessenger.Default.Send(new NavigationMessage(vm));
    }
}

using CommunityToolkit.Mvvm.Messaging.Messages;
using SimpleOfflineGarageCRM.UI.ViewModels;

namespace SimpleOfflineGarageCRM.UI.Messages;

/// <summary>
/// Published by NavigationService when the user switches to a new page.
/// MainWindowViewModel subscribes and sets CurrentViewModel accordingly.
/// </summary>
public class NavigationMessage : ValueChangedMessage<ViewModelBase>
{
    public NavigationMessage(ViewModelBase viewModel) : base(viewModel) { }
}

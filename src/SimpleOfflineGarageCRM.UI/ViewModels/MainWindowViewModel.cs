using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.UI.Messages;
using SimpleOfflineGarageCRM.UI.Models;
using MaterialDesignThemes.Wpf;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// ViewModel for the application shell (MainWindow).
/// Owns the current page ViewModel and the navigation sidebar state.
/// Receives NavigationMessage from NavigationService via WeakReferenceMessenger.
/// </summary>
public partial class MainWindowViewModel : ViewModelBase,
    IRecipient<NavigationMessage>,
    IRecipient<SettingsChangedMessage>
{
    private readonly INavigationService _navigationService;
    private readonly ISettingsService _settingsService;
    private bool _syncingNavigation;

    [ObservableProperty]
    private ViewModelBase? _currentViewModel;

    [ObservableProperty]
    private NavigationItem? _selectedNavigationItem;

    [ObservableProperty]
    private string _globalSearchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    private string _garageName = "Garage CRM";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLogo))]
    private string? _logoPath;

    public string WindowTitle => GarageName;
    public bool HasLogo => !string.IsNullOrWhiteSpace(LogoPath);

    /// <summary>
    /// The navigation items displayed in the left sidebar, in order.
    /// </summary>
    public ObservableCollection<NavigationItem> NavigationItems { get; } = new()
    {
        new NavigationItem("Dashboard",  PackIconKind.ViewDashboard,       typeof(DashboardViewModel)),
        new NavigationItem("Customers",  PackIconKind.AccountGroup,        typeof(CustomerListViewModel)),
        new NavigationItem("Vehicles",   PackIconKind.Car,                 typeof(VehicleListViewModel)),
        new NavigationItem("Invoices",   PackIconKind.FileDocument,        typeof(InvoiceListViewModel)),
        new NavigationItem("Templates",  PackIconKind.FileDocumentMultiple, typeof(TemplateListViewModel)),
        new NavigationItem("Settings",   PackIconKind.Cog,                 typeof(SettingsViewModel)),
    };

    public MainWindowViewModel(INavigationService navigationService, ISettingsService settingsService)
    {
        _navigationService = navigationService;
        _settingsService = settingsService;
        WeakReferenceMessenger.Default.Register<NavigationMessage>(this);
        WeakReferenceMessenger.Default.Register<SettingsChangedMessage>(this);
        _ = LoadBrandingAsync();
    }

    private async Task LoadBrandingAsync()
    {
        try
        {
            ApplyBranding(await _settingsService.GetSettingsAsync());
        }
        catch
        {
            // Keep safe built-in branding if settings cannot be read at startup.
        }
    }

    /// <summary>
    /// Called by the ListBox when the user selects a navigation item.
    /// Triggers navigation to the corresponding page.
    /// </summary>
    partial void OnSelectedNavigationItemChanged(NavigationItem? value)
    {
        if (value is not null && !_syncingNavigation)
            _navigationService.NavigateTo(value.ViewModelType);
    }

    /// <summary>
    /// Receives the result of a NavigateTo() call and updates the displayed page.
    /// </summary>
    public void Receive(NavigationMessage message)
    {
        CurrentViewModel = message.Value;

        var navigationItem = NavigationItems.FirstOrDefault(
            item => item.ViewModelType == message.Value.GetType());
        if (navigationItem is null || ReferenceEquals(SelectedNavigationItem, navigationItem))
            return;

        _syncingNavigation = true;
        try
        {
            SelectedNavigationItem = navigationItem;
        }
        finally
        {
            _syncingNavigation = false;
        }
    }

    public void Receive(SettingsChangedMessage message) => ApplyBranding(message.Value);

    private void ApplyBranding(BusinessSettingsDto settings)
    {
        GarageName = string.IsNullOrWhiteSpace(settings.GarageName)
            ? "Garage CRM"
            : settings.GarageName;
        LogoPath = File.Exists(settings.LogoPath) ? settings.LogoPath : null;
    }

    /// <summary>
    /// Navigates to the Dashboard on application startup.
    /// </summary>
    public void NavigateToDashboard()
    {
        SelectedNavigationItem = NavigationItems[0];
    }
}

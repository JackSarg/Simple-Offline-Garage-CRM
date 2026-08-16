using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Application.Services;
using SimpleOfflineGarageCRM.UI.Messages;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

public partial class QuickStartViewModel : ViewModelBase
{
    private readonly ISettingsService _settingsService;
    private BusinessSettingsDto _settings = new();

    [ObservableProperty] private string _garageName = "My Garage";
    [ObservableProperty] private string _invoiceHeaderTitle = "My Garage";
    [ObservableProperty] private string _serviceOfferings = "Servicing · Repairs · M.O.T.'s";
    [ObservableProperty] private string _address = string.Empty;
    [ObservableProperty] private string _town = string.Empty;
    [ObservableProperty] private string _postcode = string.Empty;
    [ObservableProperty] private string _phoneNumber = string.Empty;
    [ObservableProperty] private string _mobileNumber = string.Empty;
    [ObservableProperty] private string? _logoPath;
    [ObservableProperty] private string _invoiceStorageBasePath = InvoiceStoragePathBuilder.GetDefaultBasePath();
    [ObservableProperty] private decimal _defaultMotPrice = 58m;
    [ObservableProperty] private bool _isSaving;
    [ObservableProperty] private string? _validationMessage;

    public QuickStartViewModel(ISettingsService settingsService) => _settingsService = settingsService;

    public async Task InitialiseAsync()
    {
        _settings = await _settingsService.GetSettingsAsync();
        GarageName = _settings.GarageName;
        InvoiceHeaderTitle = _settings.InvoiceHeaderTitle ?? _settings.GarageName;
        ServiceOfferings = _settings.ServiceOfferings ?? ServiceOfferings;
        Address = _settings.AddressLine1 ?? string.Empty;
        Town = _settings.Town ?? string.Empty;
        Postcode = _settings.Postcode ?? string.Empty;
        PhoneNumber = _settings.PhoneNumber ?? string.Empty;
        MobileNumber = _settings.MobileNumber ?? string.Empty;
        LogoPath = _settings.LogoPath;
        InvoiceStorageBasePath = _settings.InvoiceStorageBasePath;
        DefaultMotPrice = _settings.DefaultMotPrice;
    }

    [RelayCommand]
    private void BrowseLogo()
    {
        var dialog = new OpenFileDialog { Title = "Choose garage logo", Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp", CheckFileExists = true };
        if (dialog.ShowDialog() == true) LogoPath = dialog.FileName;
    }

    [RelayCommand]
    private void BrowseInvoiceFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Choose invoice archive folder", Multiselect = false };
        if (dialog.ShowDialog() == true) InvoiceStorageBasePath = dialog.FolderName;
    }

    [RelayCommand]
    private async Task FinishAsync()
    {
        if (string.IsNullOrWhiteSpace(GarageName)) { ValidationMessage = "Enter the garage name."; return; }
        if (string.IsNullOrWhiteSpace(InvoiceStorageBasePath)) { ValidationMessage = "Choose an invoice folder."; return; }
        if (DefaultMotPrice < 0) { ValidationMessage = "The MOT price cannot be negative."; return; }

        try
        {
            IsSaving = true;
            Directory.CreateDirectory(InvoiceStorageBasePath);
            _settings.GarageName = GarageName.Trim();
            _settings.InvoiceHeaderTitle = Clean(InvoiceHeaderTitle) ?? GarageName.Trim();
            _settings.ServiceOfferings = Clean(ServiceOfferings);
            _settings.AddressLine1 = Clean(Address);
            _settings.Town = Clean(Town);
            _settings.Postcode = Clean(Postcode);
            _settings.PhoneNumber = Clean(PhoneNumber);
            _settings.MobileNumber = Clean(MobileNumber);
            _settings.InvoiceStorageBasePath = InvoiceStorageBasePath.Trim();
            _settings.DefaultMotPrice = DefaultMotPrice;
            _settings.LogoPath = CopyLogoToAppData(LogoPath);
            _settings.IsSetupComplete = true;
            await _settingsService.SaveSettingsAsync(_settings);
            WeakReferenceMessenger.Default.Send(new SettingsChangedMessage(_settings));
            DialogHost.Close("RootDialog", true);
        }
        catch (Exception ex) { ValidationMessage = $"Setup could not be completed: {ex.Message}"; }
        finally { IsSaving = false; }
    }

    private static string? CopyLogoToAppData(string? source)
    {
        if (string.IsNullOrWhiteSpace(source) || !File.Exists(source)) return null;
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SimpleOfflineGarageCRM", "Branding");
        Directory.CreateDirectory(dir);
        var destination = Path.Combine(dir, $"garage-logo{Path.GetExtension(source).ToLowerInvariant()}");
        if (!string.Equals(Path.GetFullPath(source), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
            File.Copy(source, destination, true);
        return destination;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

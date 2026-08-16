using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Application.Services;
using SimpleOfflineGarageCRM.UI.Messages;
using Microsoft.Win32;
using System.Windows;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settingsService;
    private readonly IInvoiceArchiveService _invoiceArchiveService;
    private readonly IDataBackupService _dataBackupService;
    private BusinessSettingsDto _settings = new();

    [ObservableProperty]
    private string _garageName = "Garage CRM";

    [ObservableProperty]
    private string _invoiceHeaderTitle = "Garage CRM";

    [ObservableProperty]
    private string _serviceOfferings = "Servicing · Repairs · M.O.T.'s";

    [ObservableProperty]
    private string _addressLine1 = string.Empty;

    [ObservableProperty]
    private string _addressLine2 = string.Empty;

    [ObservableProperty]
    private string _town = string.Empty;

    [ObservableProperty]
    private string _county = string.Empty;

    [ObservableProperty]
    private string _postcode = string.Empty;

    [ObservableProperty]
    private string _phoneNumber = string.Empty;

    [ObservableProperty]
    private string _mobileNumber = string.Empty;

    [ObservableProperty]
    private string _vatNumber = string.Empty;

    [ObservableProperty]
    private string _paymentRecipientName = string.Empty;

    [ObservableProperty]
    private string _bacsName = string.Empty;

    [ObservableProperty]
    private string _bankAccountNumber = string.Empty;

    [ObservableProperty]
    private string _bankSortCode = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLogo))]
    [NotifyPropertyChangedFor(nameof(LogoFileName))]
    private string? _logoPath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StorageExample))]
    private string _invoiceStorageBasePath = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isSaving;

    [ObservableProperty]
    private bool _isDataTransferRunning;

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private decimal _defaultMotPrice = 58.00m;

    [ObservableProperty]
    private bool _hasError;

    public bool HasLogo => !string.IsNullOrWhiteSpace(LogoPath) && File.Exists(LogoPath);
    public string LogoFileName => HasLogo ? Path.GetFileName(LogoPath) ?? "Selected logo" : "No logo selected";

    public string StorageExample => Path.Combine(
        string.IsNullOrWhiteSpace(InvoiceStorageBasePath)
            ? InvoiceStoragePathBuilder.GetDefaultBasePath()
            : InvoiceStorageBasePath,
        "Smith_Jane",
        "AB12 CDE");

    public SettingsViewModel(
        ISettingsService settingsService,
        IInvoiceArchiveService invoiceArchiveService,
        IDataBackupService dataBackupService)
    {
        _settingsService = settingsService;
        _invoiceArchiveService = invoiceArchiveService;
        _dataBackupService = dataBackupService;
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            _settings = await _settingsService.GetSettingsAsync();
            GarageName = _settings.GarageName;
            InvoiceHeaderTitle = _settings.InvoiceHeaderTitle ?? _settings.GarageName;
            ServiceOfferings = _settings.ServiceOfferings ?? string.Empty;
            AddressLine1 = _settings.AddressLine1 ?? string.Empty;
            AddressLine2 = _settings.AddressLine2 ?? string.Empty;
            Town = _settings.Town ?? string.Empty;
            County = _settings.County ?? string.Empty;
            Postcode = _settings.Postcode ?? string.Empty;
            PhoneNumber = _settings.PhoneNumber ?? string.Empty;
            MobileNumber = _settings.MobileNumber ?? string.Empty;
            VatNumber = _settings.VatNumber ?? string.Empty;
            PaymentRecipientName = _settings.PaymentRecipientName ?? string.Empty;
            BacsName = _settings.BacsName ?? string.Empty;
            BankAccountNumber = _settings.BankAccountNumber ?? string.Empty;
            BankSortCode = _settings.BankSortCode ?? string.Empty;
            DefaultMotPrice = _settings.DefaultMotPrice;
            LogoPath = _settings.LogoPath;
            InvoiceStorageBasePath = string.IsNullOrWhiteSpace(_settings.InvoiceStorageBasePath)
                ? InvoiceStoragePathBuilder.GetDefaultBasePath()
                : _settings.InvoiceStorageBasePath;
        }
        catch (Exception ex)
        {
            SetStatus($"Could not load settings: {ex.Message}", true);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void BrowseLogo()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose garage logo",
            Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp|PNG files|*.png|JPEG files|*.jpg;*.jpeg|All files|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
            LogoPath = dialog.FileName;
    }

    [RelayCommand]
    private void ClearLogo() => LogoPath = null;

    [RelayCommand]
    private void BrowseStorageFolder()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Choose invoice archive folder",
            Multiselect = false,
            InitialDirectory = Directory.Exists(InvoiceStorageBasePath)
                ? InvoiceStorageBasePath
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };

        if (dialog.ShowDialog() == true)
            InvoiceStorageBasePath = dialog.FolderName;
    }

    [RelayCommand]
    private void UseDefaultFolder() =>
        InvoiceStorageBasePath = InvoiceStoragePathBuilder.GetDefaultBasePath();

    [RelayCommand]
    private async Task ExportDataAsync()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export garage data",
            Filter = "Garage CRM backup (*.garagebackup)|*.garagebackup|JSON files (*.json)|*.json",
            DefaultExt = ".garagebackup",
            AddExtension = true,
            FileName = $"GarageCRM-Backup-{DateTime.Today:yyyy-MM-dd}.garagebackup",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            IsDataTransferRunning = true;
            var result = await _dataBackupService.ExportAsync(dialog.FileName);
            SetStatus($"Backup exported: {result.CustomerCount} customers, {result.VehicleCount} vehicles and {result.InvoiceCount} invoices.", false);
        }
        catch (Exception ex)
        {
            SetStatus($"Could not export data: {ex.Message}", true);
        }
        finally { IsDataTransferRunning = false; }
    }

    [RelayCommand]
    private async Task ImportDataAsync()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import garage data",
            Filter = "Garage CRM backup (*.garagebackup;*.json)|*.garagebackup;*.json|All files|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog() != true) return;

        var confirmed = MessageBox.Show(
            "Importing this backup will replace all current customers, vehicles and invoices. Garage settings and templates will not be changed.\n\nContinue?",
            "Restore garage data",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (confirmed != MessageBoxResult.Yes) return;

        try
        {
            IsDataTransferRunning = true;
            var result = await _dataBackupService.ImportAsync(dialog.FileName);
            try
            {
                var archive = await _invoiceArchiveService.ArchiveAllAsync();
                SetStatus(
                    $"Import complete: {result.CustomerCount} customers, {result.VehicleCount} vehicles and {result.InvoiceCount} invoices restored. {archive.ArchivedCount} invoice PDF(s) generated. Reopen a page to refresh its data.",
                    archive.FailedCount > 0);
            }
            catch (Exception archiveException)
            {
                SetStatus($"Data imported successfully, but invoice PDFs could not be regenerated: {archiveException.Message}", true);
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Could not import data. Your existing data was not changed: {ex.Message}", true);
        }
        finally { IsDataTransferRunning = false; }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        StatusMessage = null;
        HasError = false;

        if (string.IsNullOrWhiteSpace(GarageName))
        {
            SetStatus("Garage name is required.", true);
            return;
        }

        if (!string.IsNullOrWhiteSpace(LogoPath) && !File.Exists(LogoPath))
        {
            SetStatus("The selected logo file no longer exists.", true);
            return;
        }

        if (DefaultMotPrice < 0)
        {
            SetStatus("The default MOT price cannot be negative.", true);
            return;
        }

        var basePath = string.IsNullOrWhiteSpace(InvoiceStorageBasePath)
            ? InvoiceStoragePathBuilder.GetDefaultBasePath()
            : InvoiceStorageBasePath.Trim();

        try
        {
            IsSaving = true;
            Directory.CreateDirectory(basePath);

            _settings.GarageName = GarageName.Trim();
            _settings.InvoiceHeaderTitle = Clean(InvoiceHeaderTitle);
            _settings.ServiceOfferings = Clean(ServiceOfferings);
            _settings.AddressLine1 = Clean(AddressLine1);
            _settings.AddressLine2 = Clean(AddressLine2);
            _settings.Town = Clean(Town);
            _settings.County = Clean(County);
            _settings.Postcode = Clean(Postcode);
            _settings.PhoneNumber = Clean(PhoneNumber);
            _settings.MobileNumber = Clean(MobileNumber);
            _settings.VatNumber = Clean(VatNumber);
            _settings.PaymentRecipientName = Clean(PaymentRecipientName);
            _settings.BacsName = Clean(BacsName);
            _settings.BankAccountNumber = Clean(BankAccountNumber);
            _settings.BankSortCode = Clean(BankSortCode);
            _settings.DefaultMotPrice = DefaultMotPrice;
            _settings.LogoPath = string.IsNullOrWhiteSpace(LogoPath) ? null : LogoPath;
            _settings.InvoiceStorageBasePath = basePath;
            await _settingsService.SaveSettingsAsync(_settings);

            GarageName = _settings.GarageName;
            InvoiceStorageBasePath = basePath;
            WeakReferenceMessenger.Default.Send(new SettingsChangedMessage(_settings));
            var archive = await _invoiceArchiveService.ArchiveAllAsync();
            if (archive.FailedCount == 0)
            {
                SetStatus(
                    $"Settings saved. {archive.ArchivedCount} invoice PDF(s) populated in the archive.",
                    false);
            }
            else
            {
                SetStatus(
                    $"Settings saved and {archive.ArchivedCount} invoice PDF(s) archived, but {archive.FailedCount} failed.",
                    true);
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Could not save settings: {ex.Message}", true);
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void SetStatus(string message, bool isError)
    {
        HasError = isError;
        StatusMessage = message;
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

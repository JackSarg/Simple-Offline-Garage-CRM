using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Domain.Enums;
using SimpleOfflineGarageCRM.UI.Views;
using MaterialDesignThemes.Wpf;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// ViewModel for the Invoices list page.
/// Supports text search and payment-status filtering.
/// </summary>
public partial class InvoiceListViewModel : ViewModelBase
{
    private readonly IInvoiceService _invoiceService;
    private readonly IPdfService _pdfService;
    private readonly IInvoiceArchiveService _invoiceArchiveService;
    private readonly IServiceProvider _serviceProvider;
    private CancellationTokenSource? _searchCts;
    private bool _isInitialised;
    private bool _settingCustomerFilter;
    private int? _customerFilterId;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditInvoiceCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteInvoiceCommand))]
    [NotifyCanExecuteChangedFor(nameof(DuplicateInvoiceCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportPdfCommand))]
    [NotifyCanExecuteChangedFor(nameof(PrintInvoiceCommand))]
    private InvoiceDto? _selectedInvoice;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isSearchDropDownOpen;

    [ObservableProperty]
    private PaymentStatus? _statusFilter;

    [ObservableProperty]
    private string? _customerFilterName;

    public ObservableCollection<InvoiceDto> Invoices { get; } = new();

    /// <summary>null = "All" shown first, followed by the four enum values.</summary>
    public IReadOnlyList<PaymentStatus?> StatusFilters { get; } =
        new PaymentStatus?[] { null }.Concat(Enum.GetValues<PaymentStatus>().Cast<PaymentStatus?>()).ToArray();

    private bool HasSelectedInvoice => SelectedInvoice is not null;

    public InvoiceListViewModel(
        IInvoiceService invoiceService,
        IPdfService pdfService,
        IInvoiceArchiveService invoiceArchiveService,
        IServiceProvider serviceProvider)
    {
        _invoiceService = invoiceService;
        _pdfService = pdfService;
        _invoiceArchiveService = invoiceArchiveService;
        _serviceProvider = serviceProvider;
    }

    partial void OnSearchTextChanged(string value)
    {
        if (!_settingCustomerFilter)
        {
            _customerFilterId = null;
            CustomerFilterName = null;
        }

        if (_isInitialised)
            _ = DebounceSearchAsync();
    }

    partial void OnStatusFilterChanged(PaymentStatus? value)
    {
        if (_isInitialised)
            _ = LoadInvoicesAsync();
    }

    public void Initialise()
    {
        if (_isInitialised) return;
        _isInitialised = true;
        _ = LoadInvoicesAsync();
    }

    public void FilterByCustomer(CustomerDto customer)
    {
        _settingCustomerFilter = true;
        try
        {
            _customerFilterId = customer.Id;
            CustomerFilterName = customer.FullName;
            SearchText = customer.FullName;
        }
        finally
        {
            _settingCustomerFilter = false;
        }

        if (_isInitialised)
            _ = LoadInvoicesAsync();
    }

    [RelayCommand]
    private void ClearCustomerFilter()
    {
        _settingCustomerFilter = true;
        try
        {
            _customerFilterId = null;
            CustomerFilterName = null;
            SearchText = string.Empty;
        }
        finally
        {
            _settingCustomerFilter = false;
        }

        if (_isInitialised)
            _ = LoadInvoicesAsync();
    }

    private async Task DebounceSearchAsync()
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        try
        {
            await Task.Delay(300, _searchCts.Token);
            await LoadInvoicesAsync();
        }
        catch (OperationCanceledException) { }
    }

    private async Task LoadInvoicesAsync(int? selectId = null)
    {
        IsLoading = true;
        try
        {
            IReadOnlyList<InvoiceDto> invoices;

            if (_customerFilterId is null && string.IsNullOrWhiteSpace(SearchText) && StatusFilter is null)
                invoices = await _invoiceService.GetAllAsync();
            else if (_customerFilterId is null && !string.IsNullOrWhiteSpace(SearchText))
            {
                invoices = await _invoiceService.SearchAsync(SearchText);
                if (StatusFilter.HasValue)
                    invoices = invoices.Where(i => i.PaymentStatus == StatusFilter.Value).ToList();
            }
            else
                invoices = await _invoiceService.GetFilteredAsync(new InvoiceFilterDto
                {
                    CustomerId = _customerFilterId,
                    CustomerName = _customerFilterId.HasValue || string.IsNullOrWhiteSpace(SearchText)
                        ? null
                        : SearchText,
                    PaymentStatus = StatusFilter
                });

            Invoices.Clear();
            foreach (var inv in invoices) Invoices.Add(inv);

            IsSearchDropDownOpen = _customerFilterId is null
                && !string.IsNullOrWhiteSpace(SearchText)
                && Invoices.Count > 0;

            if (selectId.HasValue)
                SelectedInvoice = Invoices.FirstOrDefault(i => i.Id == selectId.Value);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to load invoices: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private async Task AddInvoiceAsync()
    {
        var vm = _serviceProvider.GetRequiredService<InvoiceBuilderViewModel>();
        await vm.InitialiseAsync();

        var result = await DialogHost.Show(new InvoiceBuilderView { DataContext = vm }, "RootDialog");
        if (result is not true) return;

        try
        {
            var added = await _invoiceService.AddAsync(vm.ToDto());
            await ArchiveInvoiceAsync(added);
            await LoadInvoicesAsync(added.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to save invoice: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedInvoice))]
    private async Task EditInvoiceAsync()
    {
        if (SelectedInvoice is null) return;

        var vm = _serviceProvider.GetRequiredService<InvoiceBuilderViewModel>();
        await vm.InitialiseAsync(SelectedInvoice);

        var result = await DialogHost.Show(new InvoiceBuilderView { DataContext = vm }, "RootDialog");
        if (result is not true) return;

        try
        {
            var dto = vm.ToDto();
            await _invoiceService.UpdateAsync(dto);
            var updated = await _invoiceService.GetByIdAsync(dto.Id) ?? dto;
            await ArchiveInvoiceAsync(updated);
            await LoadInvoicesAsync(dto.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to update invoice: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedInvoice))]
    private async Task DeleteInvoiceAsync()
    {
        if (SelectedInvoice is null) return;

        var confirm = MessageBox.Show(
            $"Delete invoice {SelectedInvoice.InvoiceNumber}?\n\nThis action cannot be undone.",
            "Delete Invoice", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            await _invoiceService.DeleteAsync(SelectedInvoice.Id);
            SelectedInvoice = null;
            await LoadInvoicesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to delete invoice: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedInvoice))]
    private async Task DuplicateInvoiceAsync()
    {
        if (SelectedInvoice is null) return;
        try
        {
            var duplicate = await _invoiceService.DuplicateAsync(SelectedInvoice.Id);
            await ArchiveInvoiceAsync(duplicate);
            await LoadInvoicesAsync(duplicate.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to duplicate invoice: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedInvoice))]
    private async Task ExportPdfAsync()
    {
        if (SelectedInvoice is null) return;

        var dlg = new SaveFileDialog
        {
            Title       = "Save Invoice PDF",
            FileName    = $"Invoice_{SelectedInvoice.InvoiceNumber}",
            DefaultExt  = ".pdf",
            Filter      = "PDF files (*.pdf)|*.pdf",
            AddExtension = true
        };

        if (dlg.ShowDialog() != true) return;

        try
        {
            var bytes = await _pdfService.GenerateInvoicePdfAsync(SelectedInvoice);
            await File.WriteAllBytesAsync(dlg.FileName, bytes);

            var open = MessageBox.Show(
                $"PDF saved to:\n{dlg.FileName}\n\nOpen it now?",
                "Export Successful", MessageBoxButton.YesNo, MessageBoxImage.Information);

            if (open == MessageBoxResult.Yes)
                Process.Start(new ProcessStartInfo { FileName = dlg.FileName, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to export PDF: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task InvoiceWizardAsync()
    {
        try
        {
            await RunInvoiceWizardAsync();
        }
        catch (Exception ex)
        {
            IsSearchDropDownOpen = false;
            MessageBox.Show($"The Invoice Wizard could not continue:\n\n{ex.Message}",
                "Invoice Wizard", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task RunInvoiceWizardAsync()
    {
        var customerService = _serviceProvider.GetRequiredService<ICustomerService>();
        var vehicleService = _serviceProvider.GetRequiredService<IVehicleService>();

        CustomerDto? customer = null;
        VehicleDto? vehicle = null;

        while (customer is null)
        {
            var customers = await customerService.GetAllAsync();
            var customerStep = new InvoiceWizardCustomerStepViewModel(customers);
            var customerResult = await DialogHost.Show(
                new InvoiceWizardCustomerStepView { DataContext = customerStep }, "RootDialog");

            if (customerResult is CustomerDto selectedCustomer)
            {
                customer = selectedCustomer;
            }
            else if (customerResult is InvoiceWizardResult.NewCustomer)
            {
                var detail = new CustomerDetailViewModel();
                detail.Initialise(null);
                var saved = await DialogHost.Show(new CustomerDetailView { DataContext = detail }, "RootDialog");
                if (saved is true)
                {
                    try
                    {
                        customer = await customerService.AddAsync(detail.ToDto());
                    }
                    catch (InvalidOperationException ex)
                    {
                        MessageBox.Show(ex.Message, "Customer already exists",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            else
            {
                return;
            }
        }

        while (vehicle is null)
        {
            var vehicles = await vehicleService.GetByCustomerAsync(customer.Id);
            var vehicleStep = new InvoiceWizardVehicleStepViewModel(customer, vehicles);
            var vehicleResult = await DialogHost.Show(
                new InvoiceWizardVehicleStepView { DataContext = vehicleStep }, "RootDialog");

            if (vehicleResult is VehicleDto selectedVehicle)
            {
                vehicle = selectedVehicle;
            }
            else if (vehicleResult is InvoiceWizardResult.NewVehicle)
            {
                var detail = _serviceProvider.GetRequiredService<VehicleDetailViewModel>();
                await detail.InitialiseAsync(null, customer.Id);
                var saved = await DialogHost.Show(new VehicleDetailView { DataContext = detail }, "RootDialog");
                if (saved is true) vehicle = await vehicleService.AddAsync(detail.ToDto());
            }
            else if (vehicleResult is InvoiceWizardResult.Back)
            {
                customer = null;
                await RestartInvoiceWizardAsync();
                return;
            }
            else
            {
                return;
            }
        }

        var builder = _serviceProvider.GetRequiredService<InvoiceBuilderViewModel>();
        await builder.InitialiseForNewAsync(customer.Id, vehicle.Id);
        var result = await DialogHost.Show(new InvoiceBuilderView { DataContext = builder }, "RootDialog");
        if (result is not true) return;

        try
        {
            var added = await _invoiceService.AddAsync(builder.ToDto());
            await ArchiveInvoiceAsync(added);
            await LoadInvoicesAsync(added.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to save invoice: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task RestartInvoiceWizardAsync() => await RunInvoiceWizardAsync();

    private async Task ArchiveInvoiceAsync(InvoiceDto invoice)
    {
        try
        {
            await _invoiceArchiveService.ArchiveInvoiceAsync(invoice);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The invoice was saved, but its PDF could not be archived automatically:\n\n{ex.Message}",
                "PDF Archive Warning",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedInvoice))]
    private async Task PrintInvoiceAsync()
    {
        if (SelectedInvoice is null) return;

        try
        {
            var bytes = await _pdfService.GenerateInvoicePdfAsync(SelectedInvoice);

            // Write to a temp file and open with the system's default PDF handler
            // (Edge / Adobe / Foxit etc.) which provides its own print dialog.
            var tempPath = Path.Combine(
                Path.GetTempPath(),
                $"LHG_{SelectedInvoice.InvoiceNumber.Replace("/", "-").Replace("\\", "-")}.pdf");

            await File.WriteAllBytesAsync(tempPath, bytes);

            Process.Start(new ProcessStartInfo
            {
                FileName        = tempPath,
                UseShellExecute = true   // opens in default PDF viewer
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to print invoice: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

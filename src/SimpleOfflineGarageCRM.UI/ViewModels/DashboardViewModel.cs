using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Domain.Enums;
using SimpleOfflineGarageCRM.UI.Views;
using MaterialDesignThemes.Wpf;
using Microsoft.Extensions.DependencyInjection;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

public partial class DashboardViewModel : ViewModelBase
{
    private readonly ICustomerService _customerService;
    private readonly IVehicleService _vehicleService;
    private readonly IInvoiceService _invoiceService;
    private readonly ISettingsService _settingsService;
    private readonly IInvoiceArchiveService _invoiceArchiveService;
    private readonly IServiceProvider _serviceProvider;
    private BusinessSettingsDto _settings = new();
    private int _refreshVersion;
    private bool _initialising = true;

    public ObservableCollection<DashboardCustomerFilter> CustomerFilters { get; } = new();
    public ICollectionView CustomerFilterView { get; }
    public ObservableCollection<InvoiceDto> RecentInvoices { get; } = new();
    public ObservableCollection<InvoiceDto> UnpaidInvoiceList { get; } = new();
    public ObservableCollection<VehicleDto> MotsDueSoon { get; } = new();
    public IReadOnlyList<DashboardTimeRange> TimeRanges { get; } =
    [
        new("Today", "Today"),
        new("Last7Days", "Last 7 days"),
        new("LastWeek", "Last week"),
        new("ThisMonth", "This month"),
        new("Last30Days", "Last 30 days"),
        new("Last3Months", "Last 3 months"),
        new("Last6Months", "Last 6 months"),
        new("ThisYear", "This year"),
        new("AllTime", "All time"),
        new("Custom", "Custom range")
    ];
    public IReadOnlyList<DashboardMotFilter> MotFilters { get; } =
    [
        new("Due", "Due within 30 days"),
        new("Overdue", "Overdue")
    ];

    [ObservableProperty] private DashboardTimeRange? _selectedTimeRange;
    [ObservableProperty] private DashboardCustomerFilter? _selectedCustomerFilter;
    [ObservableProperty] private string _dashboardCustomerSearchText = string.Empty;
    [ObservableProperty] private DashboardMotFilter? _selectedMotFilter;
    [ObservableProperty] private DateTime? _dashboardDateFrom;
    [ObservableProperty] private DateTime? _dashboardDateTo;
    [ObservableProperty] private int _totalCustomers;
    [ObservableProperty] private int _totalVehicles;
    [ObservableProperty] private int _totalInvoices;
    [ObservableProperty] private decimal _totalRevenue;
    [ObservableProperty] private int _unpaidInvoices;
    [ObservableProperty] private decimal _unpaidAmount;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string? _errorMessage;

    public bool HasRecentInvoices => RecentInvoices.Count > 0;
    public bool HasUnpaidInvoices => UnpaidInvoiceList.Count > 0;
    public bool HasMotsDueSoon => MotsDueSoon.Count > 0;

    public DashboardViewModel(
        ICustomerService customerService,
        IVehicleService vehicleService,
        IInvoiceService invoiceService,
        ISettingsService settingsService,
        IInvoiceArchiveService invoiceArchiveService,
        IServiceProvider serviceProvider)
    {
        _customerService = customerService;
        _vehicleService = vehicleService;
        _invoiceService = invoiceService;
        _settingsService = settingsService;
        _invoiceArchiveService = invoiceArchiveService;
        _serviceProvider = serviceProvider;
        CustomerFilterView = CollectionViewSource.GetDefaultView(CustomerFilters);
        CustomerFilterView.Filter = FilterDashboardCustomer;
        _ = InitialiseAsync();
    }

    partial void OnSelectedTimeRangeChanged(DashboardTimeRange? value) => FilterChanged();
    partial void OnSelectedCustomerFilterChanged(DashboardCustomerFilter? value)
    {
        if (value is not null && DashboardCustomerSearchText != value.Label)
            DashboardCustomerSearchText = value.Label;
        FilterChanged();
    }
    partial void OnDashboardCustomerSearchTextChanged(string value) => CustomerFilterView.Refresh();
    partial void OnSelectedMotFilterChanged(DashboardMotFilter? value) => FilterChanged();
    partial void OnDashboardDateFromChanged(DateTime? value) => FilterChanged();
    partial void OnDashboardDateToChanged(DateTime? value) => FilterChanged();

    private async Task InitialiseAsync()
    {
        IsLoading = true;
        try
        {
            _settings = await _settingsService.GetSettingsAsync();
            var customers = await _customerService.GetAllAsync();
            CustomerFilters.Add(new DashboardCustomerFilter(null, "All customers"));
            foreach (var customer in customers.OrderBy(c => c.LastName).ThenBy(c => c.FirstName))
                CustomerFilters.Add(new DashboardCustomerFilter(customer.Id, customer.FullName));

            SelectedTimeRange = TimeRanges.FirstOrDefault(x => x.Key == _settings.DashboardTimeRange) ?? TimeRanges[0];
            SelectedCustomerFilter = CustomerFilters.FirstOrDefault(x => x.CustomerId == _settings.DashboardCustomerId)
                ?? CustomerFilters[0];
            SelectedMotFilter = MotFilters.FirstOrDefault(x => x.Key == _settings.DashboardMotFilter) ?? MotFilters[0];
            DashboardDateFrom = _settings.DashboardDateFrom;
            DashboardDateTo = _settings.DashboardDateTo;
            _initialising = false;
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Dashboard data could not be loaded: {ex.Message}";
        }
        finally { IsLoading = false; }
    }

    private void FilterChanged()
    {
        if (_initialising || SelectedTimeRange is null || SelectedCustomerFilter is null || SelectedMotFilter is null) return;
        _ = SaveFiltersAndRefreshAsync();
    }

    private bool FilterDashboardCustomer(object item)
    {
        if (item is not DashboardCustomerFilter customer || string.IsNullOrWhiteSpace(DashboardCustomerSearchText)) return true;
        var tokens = DashboardCustomerSearchText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return tokens.All(token => customer.Label.Contains(token, StringComparison.OrdinalIgnoreCase));
    }

    private async Task SaveFiltersAndRefreshAsync()
    {
        _settings.DashboardTimeRange = SelectedTimeRange!.Key;
        _settings.DashboardCustomerId = SelectedCustomerFilter!.CustomerId;
        _settings.DashboardMotFilter = SelectedMotFilter!.Key;
        _settings.DashboardDateFrom = DashboardDateFrom;
        _settings.DashboardDateTo = DashboardDateTo;
        await _settingsService.SaveSettingsAsync(_settings);
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        var version = ++_refreshVersion;
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            var customersTask = _customerService.GetAllAsync();
            var vehiclesTask = _vehicleService.GetAllAsync();
            var invoicesTask = _invoiceService.GetAllAsync();
            await Task.WhenAll(customersTask, vehiclesTask, invoicesTask);
            if (version != _refreshVersion) return;

            var customerId = SelectedCustomerFilter?.CustomerId;
            var customers = customersTask.Result.Where(c => !customerId.HasValue || c.Id == customerId.Value).ToList();
            var vehicles = vehiclesTask.Result.Where(v => !customerId.HasValue || v.CustomerId == customerId.Value).ToList();
            var (from, to) = GetDateRange(SelectedTimeRange?.Key);
            var allCustomerInvoices = invoicesTask.Result
                .Where(i => !customerId.HasValue || i.CustomerId == customerId.Value)
                .ToList();
            var invoices = allCustomerInvoices
                .Where(i => (!from.HasValue || i.Date.Date >= from.Value) && (!to.HasValue || i.Date.Date <= to.Value))
                .ToList();

            TotalCustomers = customers.Count;
            TotalVehicles = vehicles.Count;
            TotalInvoices = invoices.Count;
            TotalRevenue = invoices.Where(i => i.PaymentStatus != PaymentStatus.Void).Sum(i => i.TotalAmount);
            // Outstanding work is operationally important, so it remains visible across all dates.
            // The customer filter still applies, but the dashboard time range does not hide old debts.
            var unpaid = allCustomerInvoices
                .Where(i => i.PaymentStatus is PaymentStatus.Unpaid or PaymentStatus.PartiallyPaid)
                .ToList();
            UnpaidInvoices = unpaid.Count;
            UnpaidAmount = unpaid.Sum(i => i.TotalAmount);

            RecentInvoices.Clear();
            foreach (var invoice in invoices.OrderByDescending(i => i.Date).ThenByDescending(i => i.CreatedAt))
                RecentInvoices.Add(invoice);

            UnpaidInvoiceList.Clear();
            foreach (var invoice in unpaid.OrderByDescending(i => i.Date).ThenByDescending(i => i.CreatedAt))
                UnpaidInvoiceList.Add(invoice);

            var motLimit = DateTime.Today.AddDays(30);
            MotsDueSoon.Clear();
            var motVehicles = SelectedMotFilter?.Key == "Overdue"
                ? vehicles.Where(v => v.MotExpiryDate.HasValue && v.MotExpiryDate.Value.Date < DateTime.Today)
                : vehicles.Where(v => v.MotExpiryDate.HasValue && v.MotExpiryDate.Value.Date >= DateTime.Today && v.MotExpiryDate.Value.Date <= motLimit);
            foreach (var vehicle in motVehicles
                         .OrderBy(v => v.MotExpiryDate).Take(8))
                MotsDueSoon.Add(vehicle);

            OnPropertyChanged(nameof(HasRecentInvoices));
            OnPropertyChanged(nameof(HasUnpaidInvoices));
            OnPropertyChanged(nameof(HasMotsDueSoon));
        }
        catch (Exception ex) { ErrorMessage = $"Dashboard data could not be loaded: {ex.Message}"; }
        finally { if (version == _refreshVersion) IsLoading = false; }
    }

    [RelayCommand]
    private async Task OpenInvoiceAsync(InvoiceDto? invoice)
    {
        if (invoice is null) return;
        var latest = await _invoiceService.GetByIdAsync(invoice.Id) ?? invoice;
        var vm = _serviceProvider.GetRequiredService<InvoiceBuilderViewModel>();
        await vm.InitialiseAsync(latest);
        var result = await DialogHost.Show(new InvoiceBuilderView { DataContext = vm }, "RootDialog");
        if (result is not true) return;

        var dto = vm.ToDto();
        await _invoiceService.UpdateAsync(dto);
        var updated = await _invoiceService.GetByIdAsync(dto.Id) ?? dto;
        await _invoiceArchiveService.ArchiveInvoiceAsync(updated);
        await RefreshAsync();
    }

    private (DateTime? From, DateTime? To) GetDateRange(string? key)
    {
        var today = DateTime.Today;
        var daysSinceMonday = (7 + (int)today.DayOfWeek - (int)DayOfWeek.Monday) % 7;
        var thisMonday = today.AddDays(-daysSinceMonday);
        return key switch
        {
            "Today" => (today, today),
            "Last7Days" => (today.AddDays(-6), today),
            "LastWeek" => (thisMonday.AddDays(-7), thisMonday.AddDays(-1)),
            "ThisMonth" => (new DateTime(today.Year, today.Month, 1), today),
            "Last30Days" => (today.AddDays(-29), today),
            "Last3Months" => (today.AddMonths(-3), today),
            "Last6Months" => (today.AddMonths(-6), today),
            "ThisYear" => (new DateTime(today.Year, 1, 1), today),
            "Custom" => NormalizeCustomRange(),
            _ => (null, null)
        };
    }

    private (DateTime? From, DateTime? To) NormalizeCustomRange()
    {
        var from = DashboardDateFrom?.Date;
        var to = DashboardDateTo?.Date;
        if (from.HasValue && to.HasValue && from > to) (from, to) = (to, from);
        return (from, to);
    }
}

public sealed record DashboardTimeRange(string Key, string Label);
public sealed record DashboardCustomerFilter(int? CustomerId, string Label);
public sealed record DashboardMotFilter(string Key, string Label);

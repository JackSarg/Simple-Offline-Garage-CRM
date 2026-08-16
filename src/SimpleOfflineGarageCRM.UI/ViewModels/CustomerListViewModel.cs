using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.UI.Views;
using MaterialDesignThemes.Wpf;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// ViewModel for the Customers list page.
/// Handles search, add, edit, and soft-delete of customers.
/// Each navigation creates a fresh transient instance and reloads data.
/// </summary>
public partial class CustomerListViewModel : ViewModelBase
{
    private readonly ICustomerService _customerService;
    private readonly INavigationService _navigationService;
    private CancellationTokenSource? _searchCts;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCustomerCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCustomerCommand))]
    private CustomerDto? _selectedCustomer;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isSearchDropDownOpen;

    public ObservableCollection<CustomerDto> Customers { get; } = new();

    private bool HasSelectedCustomer => SelectedCustomer is not null;

    public CustomerListViewModel(ICustomerService customerService, INavigationService navigationService)
    {
        _customerService = customerService;
        _navigationService = navigationService;
        _ = LoadCustomersAsync();
    }

    // ── Search ────────────────────────────────────────────────────────────────

    partial void OnSearchTextChanged(string value) => _ = DebounceSearchAsync(value);

    private async Task DebounceSearchAsync(string query)
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        try
        {
            await Task.Delay(300, _searchCts.Token);
            await LoadCustomersAsync();
        }
        catch (OperationCanceledException) { /* search superseded */ }
    }

    // ── Data Loading ──────────────────────────────────────────────────────────

    private async Task LoadCustomersAsync(int? selectId = null)
    {
        IsLoading = true;
        try
        {
            var customers = string.IsNullOrWhiteSpace(SearchText)
                ? await _customerService.GetAllAsync()
                : await _customerService.SearchAsync(SearchText);

            Customers.Clear();
            foreach (var c in customers) Customers.Add(c);

            IsSearchDropDownOpen = !string.IsNullOrWhiteSpace(SearchText) && Customers.Count > 0;

            if (selectId.HasValue)
                SelectedCustomer = Customers.FirstOrDefault(c => c.Id == selectId.Value);
        }
        catch (Exception ex)
        {
            IsSearchDropDownOpen = false;
            MessageBox.Show($"Failed to load customers: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    // ── Commands ──────────────────────────────────────────────────────────────

    [RelayCommand]
    private void ViewInvoices(CustomerDto customer)
    {
        _navigationService.NavigateTo<InvoiceListViewModel>(vm => vm.FilterByCustomer(customer));
    }

    [RelayCommand]
    private async Task AddCustomerAsync()
    {
        var vm = new CustomerDetailViewModel();
        vm.Initialise(null);

        var result = await DialogHost.Show(new CustomerDetailView { DataContext = vm }, "RootDialog");
        if (result is not true) return;

        try
        {
            var added = await _customerService.AddAsync(vm.ToDto());
            await LoadCustomersAsync(added.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to add customer: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedCustomer))]
    private async Task EditCustomerAsync()
    {
        if (SelectedCustomer is null) return;

        var vm = new CustomerDetailViewModel();
        vm.Initialise(SelectedCustomer);

        var result = await DialogHost.Show(new CustomerDetailView { DataContext = vm }, "RootDialog");
        if (result is not true) return;

        try
        {
            var dto = vm.ToDto();
            await _customerService.UpdateAsync(dto);
            await LoadCustomersAsync(dto.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to update customer: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedCustomer))]
    private async Task DeleteCustomerAsync()
    {
        if (SelectedCustomer is null) return;

        var confirm = MessageBox.Show(
            $"Delete {SelectedCustomer.FullName}?\n\nAll associated data will be hidden.",
            "Delete Customer",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            await _customerService.DeleteAsync(SelectedCustomer.Id);
            SelectedCustomer = null;
            await LoadCustomersAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to delete customer: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}


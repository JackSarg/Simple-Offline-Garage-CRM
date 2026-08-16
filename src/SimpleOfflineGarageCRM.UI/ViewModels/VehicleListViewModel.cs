using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.UI.Views;
using MaterialDesignThemes.Wpf;
using Microsoft.Extensions.DependencyInjection;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// ViewModel for the Vehicles list page.
/// VehicleDetailViewModel is resolved from DI (not newed up) because it has
/// an ICustomerService dependency.
/// </summary>
public partial class VehicleListViewModel : ViewModelBase
{
    private readonly IVehicleService _vehicleService;
    private readonly IServiceProvider _serviceProvider;
    private CancellationTokenSource? _searchCts;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditVehicleCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteVehicleCommand))]
    private VehicleDto? _selectedVehicle;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isSearchDropDownOpen;

    public ObservableCollection<VehicleDto> Vehicles { get; } = new();

    private bool HasSelectedVehicle => SelectedVehicle is not null;

    public VehicleListViewModel(IVehicleService vehicleService, IServiceProvider serviceProvider)
    {
        _vehicleService = vehicleService;
        _serviceProvider = serviceProvider;
        _ = LoadVehiclesAsync();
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
            await LoadVehiclesAsync();
        }
        catch (OperationCanceledException) { /* search superseded */ }
    }

    // ── Data Loading ──────────────────────────────────────────────────────────

    private async Task LoadVehiclesAsync(int? selectId = null)
    {
        IsLoading = true;
        try
        {
            var vehicles = string.IsNullOrWhiteSpace(SearchText)
                ? await _vehicleService.GetAllAsync()
                : await _vehicleService.SearchAsync(SearchText);

            Vehicles.Clear();
            foreach (var v in vehicles) Vehicles.Add(v);

            IsSearchDropDownOpen = !string.IsNullOrWhiteSpace(SearchText) && Vehicles.Count > 0;

            if (selectId.HasValue)
                SelectedVehicle = Vehicles.FirstOrDefault(v => v.Id == selectId.Value);
        }
        catch (Exception ex)
        {
            IsSearchDropDownOpen = false;
            MessageBox.Show($"Failed to load vehicles: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    // ── Commands ──────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task AddVehicleAsync()
    {
        var vm = _serviceProvider.GetRequiredService<VehicleDetailViewModel>();
        await vm.InitialiseAsync(null);

        var result = await DialogHost.Show(new VehicleDetailView { DataContext = vm }, "RootDialog");
        if (result is not true) return;

        try
        {
            var added = await _vehicleService.AddAsync(vm.ToDto());
            await LoadVehiclesAsync(added.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to add vehicle: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedVehicle))]
    private async Task EditVehicleAsync()
    {
        if (SelectedVehicle is null) return;

        var vm = _serviceProvider.GetRequiredService<VehicleDetailViewModel>();
        await vm.InitialiseAsync(SelectedVehicle);

        var result = await DialogHost.Show(new VehicleDetailView { DataContext = vm }, "RootDialog");
        if (result is not true) return;

        try
        {
            var dto = vm.ToDto();
            await _vehicleService.UpdateAsync(dto);
            await LoadVehiclesAsync(dto.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to update vehicle: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedVehicle))]
    private async Task DeleteVehicleAsync()
    {
        if (SelectedVehicle is null) return;

        var confirm = MessageBox.Show(
            $"Delete {SelectedVehicle.DisplayName}?\n\nThis vehicle will be hidden from all lists.",
            "Delete Vehicle",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            await _vehicleService.DeleteAsync(SelectedVehicle.Id);
            SelectedVehicle = null;
            await LoadVehiclesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to delete vehicle: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}


using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SimpleOfflineGarageCRM.Application.DTOs;
using MaterialDesignThemes.Wpf;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

public partial class InvoiceWizardCustomerStepViewModel : ObservableObject
{
    public ObservableCollection<CustomerDto> Customers { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
    private CustomerDto? _selectedCustomer;

    public InvoiceWizardCustomerStepViewModel(IEnumerable<CustomerDto> customers)
    {
        foreach (var customer in customers.OrderBy(c => c.LastName).ThenBy(c => c.FirstName))
            Customers.Add(customer);
    }

    [RelayCommand(CanExecute = nameof(CanContinue))]
    private void Continue() => DialogHost.Close("RootDialog", SelectedCustomer);

    private bool CanContinue() => SelectedCustomer is not null;

    [RelayCommand]
    private void NewCustomer() => DialogHost.Close("RootDialog", InvoiceWizardResult.NewCustomer);

    [RelayCommand]
    private void Cancel() => DialogHost.Close("RootDialog", InvoiceWizardResult.Cancelled);
}

public partial class InvoiceWizardVehicleStepViewModel : ObservableObject
{
    public CustomerDto Customer { get; }
    public ObservableCollection<VehicleDto> Vehicles { get; } = new();
    public bool HasVehicles => Vehicles.Count > 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
    private VehicleDto? _selectedVehicle;

    public InvoiceWizardVehicleStepViewModel(CustomerDto customer, IEnumerable<VehicleDto> vehicles)
    {
        Customer = customer;
        foreach (var vehicle in vehicles.OrderBy(v => v.Registration)) Vehicles.Add(vehicle);
    }

    [RelayCommand(CanExecute = nameof(CanContinue))]
    private void Continue() => DialogHost.Close("RootDialog", SelectedVehicle);

    private bool CanContinue() => SelectedVehicle is not null;

    [RelayCommand]
    private void NewVehicle() => DialogHost.Close("RootDialog", InvoiceWizardResult.NewVehicle);

    [RelayCommand]
    private void Back() => DialogHost.Close("RootDialog", InvoiceWizardResult.Back);

    [RelayCommand]
    private void Cancel() => DialogHost.Close("RootDialog", InvoiceWizardResult.Cancelled);
}

public enum InvoiceWizardResult { Cancelled, NewCustomer, NewVehicle, Back }

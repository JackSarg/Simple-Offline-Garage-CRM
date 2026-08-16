using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Domain.Enums;
using MaterialDesignThemes.Wpf;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// ViewModel for the Add / Edit Vehicle dialog.
/// Loads all customers so a ComboBox can be populated.
/// Resolved from DI (not newed up) because it takes ICustomerService.
/// </summary>
public partial class VehicleDetailViewModel : ObservableValidator
{
    private readonly ICustomerService _customerService;
    private int _existingId;

    // ── Lookup data ───────────────────────────────────────────────────────────

    public ObservableCollection<CustomerDto> Customers { get; } = new();

    /// <summary>All FuelType values for the ComboBox.</summary>
    public IReadOnlyList<FuelType> FuelTypes { get; } =
        Enum.GetValues<FuelType>().ToArray();

    // ── Form Fields ───────────────────────────────────────────────────────────

    [ObservableProperty]
    [Required(ErrorMessage = "Please select a customer")]
    private CustomerDto? _selectedCustomer;

    [ObservableProperty]
    [Required(ErrorMessage = "Registration is required")]
    [MaxLength(20, ErrorMessage = "Maximum 20 characters")]
    private string _registration = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Make is required")]
    [MaxLength(50, ErrorMessage = "Maximum 50 characters")]
    private string _make = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Model is required")]
    [MaxLength(50, ErrorMessage = "Maximum 50 characters")]
    private string _model = string.Empty;

    [ObservableProperty]
    private string? _yearText;          // string → int? conversion in ToDto()

    [ObservableProperty]
    private string? _colour;

    [ObservableProperty]
    private string? _engineSize;

    [ObservableProperty]
    private FuelType _fuelType = FuelType.Petrol;

    [ObservableProperty]
    private DateTime? _motExpiryDate;

    [ObservableProperty]
    private string? _currentMileageText;  // string → int? conversion in ToDto()

    [ObservableProperty]
    private string? _serviceNotes;

    // ── Dialog State ──────────────────────────────────────────────────────────

    [ObservableProperty]
    private string _title = "New Vehicle";

    // ── Constructor ───────────────────────────────────────────────────────────

    public VehicleDetailViewModel(ICustomerService customerService)
        => _customerService = customerService;

    // ── Initialisation ────────────────────────────────────────────────────────

    /// <summary>
    /// Load customer list then populate form fields.
    /// Must be awaited before showing the dialog.
    /// </summary>
    public async Task InitialiseAsync(VehicleDto? vehicle, int? preselectedCustomerId = null)
    {
        var customers = await _customerService.GetAllAsync();
        Customers.Clear();
        foreach (var c in customers) Customers.Add(c);

        if (vehicle is null)
        {
            Title = "New Vehicle";
            _existingId = 0;
            if (preselectedCustomerId.HasValue)
                SelectedCustomer = Customers.FirstOrDefault(c => c.Id == preselectedCustomerId.Value);
            return;
        }

        Title = $"Edit Vehicle — {vehicle.Registration}";
        _existingId = vehicle.Id;
        SelectedCustomer = Customers.FirstOrDefault(c => c.Id == vehicle.CustomerId);
        Registration = vehicle.Registration;
        Make = vehicle.Make;
        Model = vehicle.Model;
        YearText = vehicle.Year?.ToString();
        Colour = vehicle.Colour;
        EngineSize = vehicle.EngineSize;
        FuelType = vehicle.FuelType;
        MotExpiryDate = vehicle.MotExpiryDate;
        CurrentMileageText = vehicle.CurrentMileage?.ToString();
        ServiceNotes = vehicle.ServiceNotes;
    }

    /// <summary>Builds a DTO from the current form values.</summary>
    public VehicleDto ToDto() => new()
    {
        Id = _existingId,
        CustomerId = SelectedCustomer!.Id,
        Registration = Registration.Trim().ToUpper(),
        Make = Make.Trim(),
        Model = Model.Trim(),
        Year = int.TryParse(YearText, out var y) ? y : null,
        Colour = TrimmedOrNull(Colour),
        EngineSize = TrimmedOrNull(EngineSize),
        FuelType = FuelType,
        MotExpiryDate = MotExpiryDate,
        CurrentMileage = int.TryParse(CurrentMileageText, out var m) ? m : null,
        ServiceNotes = TrimmedOrNull(ServiceNotes)
    };

    // ── Commands ──────────────────────────────────────────────────────────────

    [RelayCommand]
    private void Save()
    {
        ValidateAllProperties();
        if (HasErrors) return;

        DialogHost.Close("RootDialog", true);
    }

    [RelayCommand]
    private void Cancel() => DialogHost.Close("RootDialog", false);

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string? TrimmedOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

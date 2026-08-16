using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SimpleOfflineGarageCRM.Application.DTOs;
using MaterialDesignThemes.Wpf;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// ViewModel for the Add / Edit Customer dialog.
/// Inherits ObservableValidator so data annotations ([Required], [EmailAddress], etc.)
/// are enforced when SaveCommand is executed.
/// </summary>
public partial class CustomerDetailViewModel : ObservableValidator
{
    // ── Form Fields ───────────────────────────────────────────────────────────

    [ObservableProperty]
    [Required(ErrorMessage = "First name is required")]
    [MaxLength(100, ErrorMessage = "Maximum 100 characters")]
    private string _firstName = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Last name is required")]
    [MaxLength(100, ErrorMessage = "Maximum 100 characters")]
    private string _lastName = string.Empty;

    [ObservableProperty]
    private string? _address;

    [ObservableProperty]
    [MaxLength(20, ErrorMessage = "Maximum 20 characters")]
    private string? _postcode;

    [ObservableProperty]
    [MaxLength(30, ErrorMessage = "Maximum 30 characters")]
    private string? _phoneNumber;

    [ObservableProperty]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    [MaxLength(200, ErrorMessage = "Maximum 200 characters")]
    private string? _email;

    [ObservableProperty]
    private string? _notes;

    // ── Dialog State ──────────────────────────────────────────────────────────

    [ObservableProperty]
    private string _title = "New Customer";

    private int _existingId;

    // ── Initialisation ────────────────────────────────────────────────────────

    /// <summary>
    /// Call before showing the dialog.
    /// Pass null for a new customer, or an existing DTO to populate the edit form.
    /// </summary>
    public void Initialise(CustomerDto? customer)
    {
        if (customer is null)
        {
            Title = "New Customer";
            _existingId = 0;
            return;
        }

        Title = $"Edit Customer — {customer.FullName}";
        _existingId = customer.Id;
        FirstName = customer.FirstName;
        LastName = customer.LastName;
        Address = customer.Address;
        Postcode = customer.Postcode;
        PhoneNumber = customer.PhoneNumber;
        Email = customer.Email;
        Notes = customer.Notes;
    }

    /// <summary>Builds a DTO from the current form values, ready for the service layer.</summary>
    public CustomerDto ToDto() => new()
    {
        Id = _existingId,
        FirstName = FirstName.Trim(),
        LastName = LastName.Trim(),
        Address = TrimmedOrNull(Address),
        Postcode = TrimmedOrNull(Postcode),
        PhoneNumber = TrimmedOrNull(PhoneNumber),
        Email = TrimmedOrNull(Email),
        Notes = TrimmedOrNull(Notes)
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

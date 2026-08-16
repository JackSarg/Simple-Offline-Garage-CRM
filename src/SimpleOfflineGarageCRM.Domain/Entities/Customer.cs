namespace SimpleOfflineGarageCRM.Domain.Entities;

/// <summary>
/// Represents a garage customer. One customer can own many vehicles.
/// </summary>
public class Customer : SoftDeletableEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Postcode { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? Notes { get; set; }

    // Computed helper — not stored in database
    public string FullName => $"{FirstName} {LastName}".Trim();

    // Navigation properties
    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

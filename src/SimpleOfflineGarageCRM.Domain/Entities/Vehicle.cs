using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.Domain.Entities;

/// <summary>
/// Represents a vehicle owned by a customer.
/// Registration is unique and is the primary search key.
/// </summary>
public class Vehicle : SoftDeletableEntity
{
    public int CustomerId { get; set; }
    public string Registration { get; set; } = string.Empty;
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int? Year { get; set; }
    public string? Colour { get; set; }
    public string? EngineSize { get; set; }
    public FuelType FuelType { get; set; } = FuelType.Petrol;
    public DateTime? MotExpiryDate { get; set; }
    public string? ServiceNotes { get; set; }
    public int? CurrentMileage { get; set; }

    // Computed helper — not stored in database
    public string DisplayName => $"{Registration} — {Make} {Model}".Trim();

    // Navigation properties
    public Customer Customer { get; set; } = null!;
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.Application.DTOs;

public class VehicleDto
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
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

    public string DisplayName => $"{Registration} — {Make} {Model}".Trim();
    public string MakeModel => $"{Make} {Model}".Trim();
}

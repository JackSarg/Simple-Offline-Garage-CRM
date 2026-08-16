using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.Domain.Entities;

/// <summary>
/// Represents a service invoice issued to a customer for a specific vehicle.
/// InvoiceNumber is auto-generated in format INV-001, INV-002, etc.
/// </summary>
public class Invoice : SoftDeletableEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public int VehicleId { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public int? MileageAtService { get; set; }
    public string? WorkCarriedOut { get; set; }

    // Financials — all stored as decimal, computed by the service layer
    public decimal SubTotal { get; set; }
    public decimal VatRate { get; set; } = 20.00m;
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public PaymentMethod? PaymentMethod { get; set; }

    // File system path to the generated PDF
    public string? PdfFilePath { get; set; }
    public string? Notes { get; set; }
    public string? InternalNotes { get; set; }

    // Navigation properties
    public Customer Customer { get; set; } = null!;
    public Vehicle Vehicle { get; set; } = null!;
    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
}

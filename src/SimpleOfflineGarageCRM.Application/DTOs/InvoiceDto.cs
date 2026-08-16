using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.Application.DTOs;

public class InvoiceDto
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerFirstName { get; set; } = string.Empty;
    public string CustomerLastName { get; set; } = string.Empty;
    public string CustomerAddress { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public int VehicleId { get; set; }
    public string Registration { get; set; } = string.Empty;
    public string VehicleDescription { get; set; } = string.Empty;
    public DateTime Date { get; set; } = DateTime.Today;
    public int? MileageAtService { get; set; }
    public string? WorkCarriedOut { get; set; }
    public decimal SubTotal { get; set; }
    public decimal VatRate { get; set; } = 20.00m;
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public PaymentMethod? PaymentMethod { get; set; }
    public string? PdfFilePath { get; set; }
    public string? Notes { get; set; }
    public string? InternalNotes { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<InvoiceItemDto> Items { get; set; } = new();
}

using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.Application.DTOs;

/// <summary>
/// Filter criteria for the invoice history list.
/// All fields are optional — null values are ignored.
/// </summary>
public class InvoiceFilterDto
{
    public int? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string? Registration { get; set; }
    public string? InvoiceNumber { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public PaymentStatus? PaymentStatus { get; set; }
}

using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.Application.DTOs;

public class InvoiceItemDto
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public InvoiceItemType ItemType { get; set; } = InvoiceItemType.Labour;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
    /// <summary>Net line value before VAT.</summary>
    public decimal LineTotal { get; set; }
    public decimal VatRate { get; set; } = 20m;
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

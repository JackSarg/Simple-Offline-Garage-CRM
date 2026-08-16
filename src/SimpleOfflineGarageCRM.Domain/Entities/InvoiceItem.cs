using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.Domain.Entities;

/// <summary>
/// A single line item on an invoice — either a labour charge or a part.
/// Deleted automatically when the parent invoice is deleted (cascade).
/// </summary>
public class InvoiceItem
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public InvoiceItemType ItemType { get; set; } = InvoiceItemType.Labour;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
    /// <summary>Net value before VAT.</summary>
    public decimal LineTotal { get; set; }
    public decimal VatRate { get; set; } = 20m;
    public decimal VatAmount { get; set; }
    /// <summary>Gross value including VAT.</summary>
    public decimal TotalAmount { get; set; }

    // Navigation property
    public Invoice Invoice { get; set; } = null!;
}

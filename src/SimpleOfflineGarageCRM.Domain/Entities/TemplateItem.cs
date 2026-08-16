using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.Domain.Entities;

/// <summary>
/// A default line item belonging to an invoice template.
/// When a template is loaded, these become editable InvoiceItems.
/// </summary>
public class TemplateItem
{
    public int Id { get; set; }
    public int TemplateId { get; set; }
    public InvoiceItemType ItemType { get; set; } = InvoiceItemType.Labour;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal DefaultUnitPrice { get; set; }
    public decimal VatRate { get; set; } = 20m;

    // Navigation property
    public InvoiceTemplate Template { get; set; } = null!;
}

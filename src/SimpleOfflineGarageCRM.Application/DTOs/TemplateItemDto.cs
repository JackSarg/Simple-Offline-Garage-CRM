using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.Application.DTOs;

public class TemplateItemDto
{
    public int Id { get; set; }
    public int TemplateId { get; set; }
    public InvoiceItemType ItemType { get; set; } = InvoiceItemType.Labour;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal DefaultUnitPrice { get; set; }
    public decimal VatRate { get; set; } = 20m;
}

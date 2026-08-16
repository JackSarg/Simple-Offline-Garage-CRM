namespace SimpleOfflineGarageCRM.Domain.Entities;

/// <summary>
/// A reusable invoice template (e.g. "Full Service", "MOT", "Brake Replacement").
/// Loading a template pre-populates the invoice builder with standard items and pricing.
/// </summary>
public class InvoiceTemplate : SoftDeletableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? WorkCarriedOut { get; set; }

    // Navigation property
    public ICollection<TemplateItem> Items { get; set; } = new List<TemplateItem>();
}

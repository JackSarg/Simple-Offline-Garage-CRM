namespace SimpleOfflineGarageCRM.Application.DTOs;

/// <summary>
/// A single result returned by the global search bar.
/// EntityType identifies what was found so the UI can navigate to the right page.
/// </summary>
public class SearchResultDto
{
    public string EntityType { get; set; } = string.Empty;  // "Customer", "Vehicle", "Invoice"
    public int EntityId { get; set; }
    public string PrimaryText { get; set; } = string.Empty;
    public string SecondaryText { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
}

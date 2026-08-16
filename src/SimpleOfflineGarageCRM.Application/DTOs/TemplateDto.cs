namespace SimpleOfflineGarageCRM.Application.DTOs;

public class TemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? WorkCarriedOut { get; set; }
    public List<TemplateItemDto> Items { get; set; } = new();
}

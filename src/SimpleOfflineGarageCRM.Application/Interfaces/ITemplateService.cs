using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Interfaces;

public interface ITemplateService
{
    Task<IReadOnlyList<TemplateDto>> GetAllAsync();
    Task<TemplateDto?> GetByIdAsync(int id);
    Task<TemplateDto> AddAsync(TemplateDto dto);
    Task UpdateAsync(TemplateDto dto);
    Task DeleteAsync(int id);
    Task<InvoiceDto> LoadIntoNewInvoiceAsync(int templateId);
}

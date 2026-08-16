using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Interfaces;

public interface IInvoiceService
{
    Task<IReadOnlyList<InvoiceDto>> GetAllAsync();
    Task<IReadOnlyList<InvoiceDto>> GetAllForArchiveAsync();
    Task<InvoiceDto?> GetByIdAsync(int id);
    Task<IReadOnlyList<InvoiceDto>> SearchAsync(string query);
    Task<IReadOnlyList<InvoiceDto>> GetFilteredAsync(InvoiceFilterDto filter);
    Task<InvoiceDto> AddAsync(InvoiceDto dto);
    Task UpdateAsync(InvoiceDto dto);
    Task SetPdfFilePathAsync(int id, string filePath);
    Task DeleteAsync(int id);
    Task<InvoiceDto> DuplicateAsync(int id);
    Task<string> GenerateNextInvoiceNumberAsync();
}

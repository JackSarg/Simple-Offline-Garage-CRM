using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Interfaces;

public interface IInvoiceArchiveService
{
    Task<string> ArchiveInvoiceAsync(InvoiceDto invoice);
    Task<InvoiceArchiveResultDto> ArchiveAllAsync();
    Task<InvoiceArchiveResultDto> ArchiveMissingAsync();
}

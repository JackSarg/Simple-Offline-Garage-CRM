using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Interfaces;

/// <summary>
/// Generates the binary content of a PDF invoice.
/// Implementation in Infrastructure uses QuestPDF.
/// </summary>
public interface IPdfService
{
    Task<byte[]> GenerateInvoicePdfAsync(InvoiceDto invoice);
}

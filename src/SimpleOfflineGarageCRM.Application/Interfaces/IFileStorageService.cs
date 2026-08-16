using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Interfaces;

/// <summary>
/// Saves invoice PDFs to the file system using the folder structure:
/// {BasePath}/{LastName}_{FirstName}/{Registration}/{Date}_{InvoiceNumber}.pdf
/// </summary>
public interface IFileStorageService
{
    Task<string> SaveInvoicePdfAsync(InvoiceDto invoice, byte[] pdfBytes);
    Task<string> GetInvoicePdfPathAsync(InvoiceDto invoice);
    void OpenPdf(string filePath);
}

using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;

namespace SimpleOfflineGarageCRM.Infrastructure.Services;

public class InvoiceArchiveService : IInvoiceArchiveService
{
    private readonly IInvoiceService _invoiceService;
    private readonly IPdfService _pdfService;
    private readonly IFileStorageService _fileStorageService;

    public InvoiceArchiveService(
        IInvoiceService invoiceService,
        IPdfService pdfService,
        IFileStorageService fileStorageService)
    {
        _invoiceService = invoiceService;
        _pdfService = pdfService;
        _fileStorageService = fileStorageService;
    }

    public async Task<string> ArchiveInvoiceAsync(InvoiceDto invoice)
    {
        var previousPath = invoice.PdfFilePath;
        var pdf = await _pdfService.GenerateInvoicePdfAsync(invoice).ConfigureAwait(false);
        var filePath = await _fileStorageService.SaveInvoicePdfAsync(invoice, pdf).ConfigureAwait(false);
        await _invoiceService.SetPdfFilePathAsync(invoice.Id, filePath).ConfigureAwait(false);
        invoice.PdfFilePath = filePath;
        RemoveLegacyInvoicesFolder(previousPath, filePath);
        return filePath;
    }

    public async Task<InvoiceArchiveResultDto> ArchiveAllAsync()
    {
        var invoices = await _invoiceService.GetAllForArchiveAsync().ConfigureAwait(false);
        return await ArchiveManyAsync(invoices).ConfigureAwait(false);
    }

    public async Task<InvoiceArchiveResultDto> ArchiveMissingAsync()
    {
        var invoices = await _invoiceService.GetAllForArchiveAsync().ConfigureAwait(false);
        var needsArchive = new List<InvoiceDto>();
        foreach (var invoice in invoices)
        {
            var expectedPath = await _fileStorageService
                .GetInvoicePdfPathAsync(invoice)
                .ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(invoice.PdfFilePath)
                || !File.Exists(invoice.PdfFilePath)
                || !string.Equals(
                    Path.GetFullPath(invoice.PdfFilePath),
                    Path.GetFullPath(expectedPath),
                    StringComparison.OrdinalIgnoreCase))
            {
                needsArchive.Add(invoice);
            }
        }
        return await ArchiveManyAsync(needsArchive).ConfigureAwait(false);
    }

    private async Task<InvoiceArchiveResultDto> ArchiveManyAsync(IEnumerable<InvoiceDto> invoices)
    {
        var archived = 0;
        var failed = 0;
        foreach (var invoice in invoices)
        {
            try
            {
                await ArchiveInvoiceAsync(invoice).ConfigureAwait(false);
                archived++;
            }
            catch
            {
                failed++;
            }
        }
        return new InvoiceArchiveResultDto(archived, failed);
    }

    private static void RemoveLegacyInvoicesFolder(string? previousPath, string newPath)
    {
        if (string.IsNullOrWhiteSpace(previousPath)
            || string.Equals(previousPath, newPath, StringComparison.OrdinalIgnoreCase)
            || !File.Exists(previousPath))
            return;

        var directory = Path.GetDirectoryName(previousPath);
        if (!string.Equals(Path.GetFileName(directory), "Invoices", StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            File.Delete(previousPath);
            if (directory is not null && !Directory.EnumerateFileSystemEntries(directory).Any())
                Directory.Delete(directory);
        }
        catch
        {
            // The new canonical PDF is already safe; stale legacy cleanup can be retried manually.
        }
    }
}

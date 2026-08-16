using System.Diagnostics;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Application.Services;

namespace SimpleOfflineGarageCRM.Infrastructure.Services;

public class FileStorageService : IFileStorageService
{
    private readonly ISettingsService _settingsService;

    public FileStorageService(ISettingsService settingsService) => _settingsService = settingsService;

    public async Task<string> SaveInvoicePdfAsync(InvoiceDto invoice, byte[] pdfBytes)
    {
        var filePath = await GetInvoicePdfPathAsync(invoice);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        await File.WriteAllBytesAsync(filePath, pdfBytes);
        return filePath;
    }

    public async Task<string> GetInvoicePdfPathAsync(InvoiceDto invoice)
    {
        var settings = await _settingsService.GetSettingsAsync();
        return InvoiceStoragePathBuilder.BuildInvoiceFilePath(settings.InvoiceStorageBasePath, invoice);
    }

    public void OpenPdf(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("The stored invoice PDF could not be found.", filePath);
        Process.Start(new ProcessStartInfo { FileName = filePath, UseShellExecute = true });
    }
}

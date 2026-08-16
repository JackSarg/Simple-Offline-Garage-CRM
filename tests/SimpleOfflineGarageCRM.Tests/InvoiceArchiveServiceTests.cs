using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Infrastructure.Services;
using Moq;
using Xunit;

namespace SimpleOfflineGarageCRM.Tests;

public class InvoiceArchiveServiceTests
{
    [Fact]
    public async Task ArchiveMissingAsync_BackfillsOnlyInvoicesWithoutUsablePdfs()
    {
        var existingFile = Path.GetTempFileName();
        try
        {
            var alreadyArchived = new InvoiceDto { Id = 1, PdfFilePath = existingFile };
            var missing = new InvoiceDto { Id = 2, InvoiceNumber = "INV-002" };
            var invoiceService = new Mock<IInvoiceService>();
            invoiceService.Setup(s => s.GetAllForArchiveAsync())
                .ReturnsAsync(new[] { alreadyArchived, missing });
            var pdfService = new Mock<IPdfService>();
            pdfService.Setup(s => s.GenerateInvoicePdfAsync(missing)).ReturnsAsync([1, 2, 3]);
            var storage = new Mock<IFileStorageService>();
            storage.Setup(s => s.GetInvoicePdfPathAsync(alreadyArchived)).ReturnsAsync(existingFile);
            storage.Setup(s => s.GetInvoicePdfPathAsync(missing)).ReturnsAsync("archive.pdf");
            storage.Setup(s => s.SaveInvoicePdfAsync(missing, It.IsAny<byte[]>()))
                .ReturnsAsync("archive.pdf");
            var service = new InvoiceArchiveService(
                invoiceService.Object,
                pdfService.Object,
                storage.Object);

            var result = await service.ArchiveMissingAsync();

            Assert.Equal(1, result.ArchivedCount);
            Assert.Equal(0, result.FailedCount);
            pdfService.Verify(s => s.GenerateInvoicePdfAsync(alreadyArchived), Times.Never);
            invoiceService.Verify(s => s.SetPdfFilePathAsync(2, "archive.pdf"), Times.Once);
        }
        finally
        {
            File.Delete(existingFile);
        }
    }

    [Fact]
    public async Task ArchiveAllAsync_ContinuesWhenOneInvoiceFails()
    {
        var first = new InvoiceDto { Id = 1, InvoiceNumber = "INV-001" };
        var second = new InvoiceDto { Id = 2, InvoiceNumber = "INV-002" };
        var invoiceService = new Mock<IInvoiceService>();
        invoiceService.Setup(s => s.GetAllForArchiveAsync()).ReturnsAsync(new[] { first, second });
        var pdfService = new Mock<IPdfService>();
        pdfService.Setup(s => s.GenerateInvoicePdfAsync(first)).ThrowsAsync(new InvalidOperationException());
        pdfService.Setup(s => s.GenerateInvoicePdfAsync(second)).ReturnsAsync([4, 5, 6]);
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.SaveInvoicePdfAsync(second, It.IsAny<byte[]>())).ReturnsAsync("second.pdf");
        var service = new InvoiceArchiveService(invoiceService.Object, pdfService.Object, storage.Object);

        var result = await service.ArchiveAllAsync();

        Assert.Equal(1, result.ArchivedCount);
        Assert.Equal(1, result.FailedCount);
    }
}

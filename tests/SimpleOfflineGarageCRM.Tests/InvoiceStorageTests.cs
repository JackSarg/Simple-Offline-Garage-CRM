using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Application.Services;
using SimpleOfflineGarageCRM.Infrastructure.Services;
using Moq;
using Xunit;

namespace SimpleOfflineGarageCRM.Tests;

public class InvoiceStorageTests
{
    [Fact]
    public void BuildInvoiceFilePath_UsesRequestedFolderSchema()
    {
        var root = Path.Combine("C:", "Invoice Archive");
        var invoice = Invoice("Jane", "Smith", "AB12 CDE", "INV-042");

        var path = InvoiceStoragePathBuilder.BuildInvoiceFilePath(root, invoice);

        Assert.Equal(Path.Combine(
            root,
            "Smith_Jane",
            "AB12 CDE",
            "2026-07-11_INV-042.pdf"), path);
    }

    [Fact]
    public async Task SaveInvoicePdfAsync_CreatesCustomerVehicleInvoiceFolders()
    {
        var root = Path.Combine(Path.GetTempPath(), $"lhg-invoices-{Guid.NewGuid():N}");
        try
        {
            var settings = new Mock<ISettingsService>();
            settings.Setup(s => s.GetSettingsAsync()).ReturnsAsync(new BusinessSettingsDto
            {
                InvoiceStorageBasePath = root
            });
            var service = new FileStorageService(settings.Object);
            var invoice = Invoice("Jane", "Smith", "AB12 CDE", "INV-042");

            var path = await service.SaveInvoicePdfAsync(invoice, [1, 2, 3]);

            Assert.Equal(Path.Combine(
                root,
                "Smith_Jane",
                "AB12 CDE",
                "2026-07-11_INV-042.pdf"), path);
            Assert.Equal(new byte[] { 1, 2, 3 }, await File.ReadAllBytesAsync(path));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static InvoiceDto Invoice(string firstName, string lastName, string registration, string number) => new()
    {
        CustomerFirstName = firstName,
        CustomerLastName = lastName,
        Registration = registration,
        InvoiceNumber = number,
        Date = new DateTime(2026, 7, 11)
    };
}

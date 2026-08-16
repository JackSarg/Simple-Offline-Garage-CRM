using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Services;

public static class InvoiceStoragePathBuilder
{
    private static readonly char[] InvalidSegmentCharacters =
        Path.GetInvalidFileNameChars().Concat(['/', '\\', ':', '*', '?', '"', '<', '>', '|']).Distinct().ToArray();

    public static string GetDefaultBasePath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Garage CRM",
        "Invoice Archive");

    public static string BuildInvoiceDirectory(string basePath, InvoiceDto invoice)
    {
        var root = string.IsNullOrWhiteSpace(basePath) ? GetDefaultBasePath() : basePath.Trim();
        var lastName = SanitizeSegment(invoice.CustomerLastName, "Customer");
        var firstName = SanitizeSegment(invoice.CustomerFirstName, "Unknown");
        var customer = $"{lastName}_{firstName}";
        var registration = SanitizeSegment(invoice.Registration, "Unknown Registration");
        return Path.Combine(root, customer, registration);
    }

    public static string BuildInvoiceFilePath(string basePath, InvoiceDto invoice)
    {
        var directory = BuildInvoiceDirectory(basePath, invoice);
        var number = SanitizeSegment(invoice.InvoiceNumber, "Invoice");
        return Path.Combine(directory, $"{invoice.Date:yyyy-MM-dd}_{number}.pdf");
    }

    private static string SanitizeSegment(string? value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        var cleaned = new string(value.Trim().Select(c => InvalidSegmentCharacters.Contains(c) ? '_' : c).ToArray());
        cleaned = cleaned.Trim(' ', '.');
        return string.IsNullOrWhiteSpace(cleaned) ? fallback : cleaned;
    }
}

namespace SimpleOfflineGarageCRM.Application.DTOs;

public class BusinessSettingsDto
{
    public string GarageName { get; set; } = string.Empty;
    public string? InvoiceHeaderTitle { get; set; }
    public string? ServiceOfferings { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? Town { get; set; }
    public string? County { get; set; }
    public string? Postcode { get; set; }
    public string? PhoneNumber { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string? VatNumber { get; set; }
    public string? PaymentRecipientName { get; set; }
    public string? BacsName { get; set; }
    public string? BankAccountNumber { get; set; }
    public string? BankSortCode { get; set; }
    public string? LogoPath { get; set; }
    public string InvoiceStorageBasePath { get; set; } = string.Empty;
    public decimal DefaultVatRate { get; set; } = 20.00m;
    public decimal DefaultMotPrice { get; set; } = 58.00m;
    public string InvoiceNumberPrefix { get; set; } = "INV";
    public string DashboardTimeRange { get; set; } = "ThisMonth";
    public int? DashboardCustomerId { get; set; }
    public string DashboardMotFilter { get; set; } = "Due";
    public DateTime? DashboardDateFrom { get; set; }
    public DateTime? DashboardDateTo { get; set; }
    public bool IsSetupComplete { get; set; }
}

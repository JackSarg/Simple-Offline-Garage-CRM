namespace SimpleOfflineGarageCRM.Application.DTOs;

public class DashboardStatsDto
{
    public int TotalCustomers { get; set; }
    public int TotalVehicles { get; set; }
    public int TotalInvoices { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<InvoiceDto> RecentInvoices { get; set; } = new();
    public List<VehicleDto> MotsDueSoon { get; set; } = new();
}

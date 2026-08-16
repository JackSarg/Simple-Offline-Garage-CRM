using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Application.Services;
using SimpleOfflineGarageCRM.Domain.Entities;
using SimpleOfflineGarageCRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace SimpleOfflineGarageCRM.Infrastructure.Services;

public class SettingsService : ISettingsService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public SettingsService(IDbContextFactory<AppDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<BusinessSettingsDto> GetSettingsAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var settings = await db.BusinessSettings.FindAsync(1);
        if (settings is null)
        {
            settings = new BusinessSettings { Id = 1 };
            db.BusinessSettings.Add(settings);
            await db.SaveChangesAsync();
        }

        var dto = MapToDto(settings);
        dto.InvoiceHeaderTitle ??= dto.GarageName;
        dto.ServiceOfferings ??= "Servicing · Repairs · M.O.T.'s";
        if (string.IsNullOrWhiteSpace(dto.InvoiceStorageBasePath))
            dto.InvoiceStorageBasePath = InvoiceStoragePathBuilder.GetDefaultBasePath();
        return dto;
    }

    public async Task SaveSettingsAsync(BusinessSettingsDto dto)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var settings = await db.BusinessSettings.FindAsync(1);
        if (settings is null)
        {
            settings = new BusinessSettings { Id = 1 };
            db.BusinessSettings.Add(settings);
        }

        settings.GarageName = dto.GarageName?.Trim() ?? string.Empty;
        settings.InvoiceHeaderTitle = Clean(dto.InvoiceHeaderTitle);
        settings.ServiceOfferings = Clean(dto.ServiceOfferings);
        settings.AddressLine1 = Clean(dto.AddressLine1);
        settings.AddressLine2 = Clean(dto.AddressLine2);
        settings.Town = Clean(dto.Town);
        settings.County = Clean(dto.County);
        settings.Postcode = Clean(dto.Postcode);
        settings.PhoneNumber = Clean(dto.PhoneNumber);
        settings.MobileNumber = Clean(dto.MobileNumber);
        settings.Email = Clean(dto.Email);
        settings.VatNumber = Clean(dto.VatNumber);
        settings.PaymentRecipientName = Clean(dto.PaymentRecipientName);
        settings.BacsName = Clean(dto.BacsName);
        settings.BankAccountNumber = Clean(dto.BankAccountNumber);
        settings.BankSortCode = Clean(dto.BankSortCode);
        settings.LogoPath = Clean(dto.LogoPath);
        settings.InvoiceStorageBasePath = string.IsNullOrWhiteSpace(dto.InvoiceStorageBasePath)
            ? InvoiceStoragePathBuilder.GetDefaultBasePath()
            : dto.InvoiceStorageBasePath.Trim();
        settings.DefaultVatRate = dto.DefaultVatRate;
        settings.DefaultMotPrice = dto.DefaultMotPrice;
        settings.InvoiceNumberPrefix = string.IsNullOrWhiteSpace(dto.InvoiceNumberPrefix)
            ? "INV"
            : dto.InvoiceNumberPrefix.Trim();
        settings.DashboardTimeRange = string.IsNullOrWhiteSpace(dto.DashboardTimeRange)
            ? "ThisMonth"
            : dto.DashboardTimeRange;
        settings.DashboardCustomerId = dto.DashboardCustomerId;
        settings.DashboardMotFilter = string.IsNullOrWhiteSpace(dto.DashboardMotFilter) ? "Due" : dto.DashboardMotFilter;
        settings.DashboardDateFrom = dto.DashboardDateFrom;
        settings.DashboardDateTo = dto.DashboardDateTo;
        settings.IsSetupComplete = dto.IsSetupComplete;
        await db.SaveChangesAsync();
    }

    private static BusinessSettingsDto MapToDto(BusinessSettings s) => new()
    {
        GarageName = s.GarageName,
        InvoiceHeaderTitle = s.InvoiceHeaderTitle,
        ServiceOfferings = s.ServiceOfferings,
        AddressLine1 = s.AddressLine1,
        AddressLine2 = s.AddressLine2,
        Town = s.Town,
        County = s.County,
        Postcode = s.Postcode,
        PhoneNumber = s.PhoneNumber,
        MobileNumber = s.MobileNumber,
        Email = s.Email,
        VatNumber = s.VatNumber,
        PaymentRecipientName = s.PaymentRecipientName,
        BacsName = s.BacsName,
        BankAccountNumber = s.BankAccountNumber,
        BankSortCode = s.BankSortCode,
        LogoPath = s.LogoPath,
        InvoiceStorageBasePath = s.InvoiceStorageBasePath,
        DefaultVatRate = s.DefaultVatRate,
        DefaultMotPrice = s.DefaultMotPrice,
        InvoiceNumberPrefix = s.InvoiceNumberPrefix,
        DashboardTimeRange = s.DashboardTimeRange,
        DashboardCustomerId = s.DashboardCustomerId,
        DashboardMotFilter = s.DashboardMotFilter,
        DashboardDateFrom = s.DashboardDateFrom,
        DashboardDateTo = s.DashboardDateTo,
        IsSetupComplete = s.IsSetupComplete
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

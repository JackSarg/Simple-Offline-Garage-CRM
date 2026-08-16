using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Infrastructure.Data;
using SimpleOfflineGarageCRM.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;

namespace SimpleOfflineGarageCRM.Infrastructure;

/// <summary>
/// Extension method to register all Infrastructure services with the DI container.
/// Called once from App.xaml.cs during application startup.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string databasePath)
    {
        // QuestPDF Community licence — free for businesses under $1M revenue
        QuestPDF.Settings.License = LicenseType.Community;

        services.AddDbContextFactory<AppDbContext>(options =>
            options.UseSqlite($"Data Source={databasePath}"));

        // ── Application Services ──────────────────────────────────────────────
        services.AddTransient<ICustomerService, CustomerService>();
        services.AddTransient<IVehicleService, VehicleService>();
        services.AddTransient<IInvoiceService, InvoiceService>();
        services.AddTransient<ITemplateService, TemplateService>();
        services.AddTransient<ISettingsService, SettingsService>();
        services.AddTransient<IFileStorageService, FileStorageService>();
        services.AddTransient<IPdfService, PdfService>();
        services.AddTransient<IInvoiceArchiveService, InvoiceArchiveService>();
        services.AddTransient<IDataBackupService, DataBackupService>();

        return services;
    }
}

using System.IO;
using System.Windows;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Infrastructure;
using SimpleOfflineGarageCRM.Infrastructure.Data;
using SimpleOfflineGarageCRM.UI.Navigation;
using SimpleOfflineGarageCRM.UI.ViewModels;
using SimpleOfflineGarageCRM.UI.Views;
using MaterialDesignThemes.Wpf;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SimpleOfflineGarageCRM.UI;

public partial class App : System.Windows.Application
{
    private IHost _host = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {

        _host = Host.CreateDefaultBuilder()
            .ConfigureLogging(logging =>
            {
                // Do not register the Windows Event Log provider: standard users cannot
                // write to the .NET Runtime source, and EF warnings would abort startup.
                logging.ClearProviders();
                logging.AddDebug();
            })
            .ConfigureServices(services =>
            {
                // ── Infrastructure (database, QuestPDF licence) ────────────────
                services.AddInfrastructure(GetDatabasePath());

                // ── Navigation ────────────────────────────────────────────────
                services.AddSingleton<INavigationService, NavigationService>();

                // ── ViewModels ────────────────────────────────────────────────
                // MainWindowViewModel is a singleton (owns the current page state)
                services.AddSingleton<MainWindowViewModel>();

                // Page ViewModels are transient — fresh instance on each navigation
                services.AddTransient<DashboardViewModel>();
                services.AddTransient<CustomerListViewModel>();
                services.AddTransient<VehicleListViewModel>();
                services.AddTransient<InvoiceListViewModel>();
                services.AddTransient<TemplateListViewModel>();
                services.AddTransient<SettingsViewModel>();
                services.AddTransient<QuickStartViewModel>();

                // Dialog ViewModels (transient — new instance per dialog open)
                services.AddTransient<VehicleDetailViewModel>();
                services.AddTransient<InvoiceBuilderViewModel>();
                services.AddTransient<TemplateDetailViewModel>();

                // ── Main Window ───────────────────────────────────────────────
                services.AddSingleton<MainWindow>();
            })
            .Build();

        await _host.StartAsync();

        // Initialise the database.
        // EnsureCreated() creates the schema from the model when no migration files exist.
        // Once the .NET SDK is installed, generate a proper migration:
        //   dotnet ef migrations add InitialCreate
        //       --project src\SimpleOfflineGarageCRM.Infrastructure
        //       --startup-project src\SimpleOfflineGarageCRM.UI
        // Then replace EnsureCreatedAsync with MigrateAsync.
        using (var scope = _host.Services.CreateScope())
        {
            var factory = scope.ServiceProvider
                .GetRequiredService<IDbContextFactory<AppDbContext>>();
            await using var db = await factory.CreateDbContextAsync();
            await db.Database.EnsureCreatedAsync();
            await DatabaseSchemaUpgrade.ApplyAsync(db);
        }

        // Show the main window
        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
        await ShowQuickStartIfRequiredAsync();
        _ = BackfillInvoiceArchiveAsync();
        }
        catch (Exception ex)
        {
            var logPath = Path.Combine(Path.GetTempPath(), "SimpleOfflineGarageCRM-startup-error.txt");
            File.WriteAllText(logPath, ex.ToString());
            MessageBox.Show($"Simple Offline Garage CRM could not start.\n\n{ex.Message}\n\nDetails saved to:\n{logPath}",
                "Startup error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }
        base.OnExit(e);
    }

    /// <summary>
    /// Returns the path to the SQLite database file.
    /// Stored in %AppData%\SimpleOfflineGarageCRM\garage.db so it survives app updates.
    /// </summary>
    private static string GetDatabasePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(appData, "SimpleOfflineGarageCRM");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "garage.db");
    }

    private async Task ShowQuickStartIfRequiredAsync()
    {
        var settingsService = _host.Services.GetRequiredService<ISettingsService>();
        var settings = await settingsService.GetSettingsAsync();
        if (settings.IsSetupComplete) return;

        var viewModel = _host.Services.GetRequiredService<QuickStartViewModel>();
        await viewModel.InitialiseAsync();
        await DialogHost.Show(new QuickStartView { DataContext = viewModel }, "RootDialog");
    }

    private async Task BackfillInvoiceArchiveAsync()
    {
        try
        {
            var archive = _host.Services.GetRequiredService<IInvoiceArchiveService>();
            await archive.ArchiveMissingAsync();
        }
        catch
        {
            // Archiving must never prevent the app from starting. Settings can retry all invoices.
        }
    }

}

using SimpleOfflineGarageCRM.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace SimpleOfflineGarageCRM.Tests;

public class DatabaseSchemaUpgradeTests
{
    [Fact]
    public async Task ApplyAsync_AddsLineVatColumnsAndPreservesLegacyInvoiceRate()
    {
        var path = Path.Combine(Path.GetTempPath(), $"little-heath-{Guid.NewGuid():N}.db");
        try
        {
            await CreateLegacyDatabaseAsync(path);
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={path};Pooling=False")
                .Options;

            await using var db = new AppDbContext(options);
            await DatabaseSchemaUpgrade.ApplyAsync(db);

            await using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT VatRate, VatAmount, TotalAmount FROM InvoiceItems WHERE Id = 1";
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(20m, reader.GetDecimal(0));
            Assert.Equal(20m, reader.GetDecimal(1));
            Assert.Equal(120m, reader.GetDecimal(2));
            await reader.DisposeAsync();

            command.CommandText = "SELECT name FROM pragma_table_info('BusinessSettings')";
            var columns = new List<string>();
            await using var columnReader = await command.ExecuteReaderAsync();
            while (await columnReader.ReadAsync()) columns.Add(columnReader.GetString(0));
            Assert.Contains("InvoiceHeaderTitle", columns);
            Assert.Contains("ServiceOfferings", columns);
            Assert.Contains("MobileNumber", columns);
            Assert.Contains("DefaultMotPrice", columns);
            Assert.Contains("VatNumber", columns);
            Assert.Contains("PaymentRecipientName", columns);
            Assert.Contains("BacsName", columns);
            Assert.Contains("BankAccountNumber", columns);
            Assert.Contains("BankSortCode", columns);
            Assert.Contains("DashboardTimeRange", columns);
            Assert.Contains("DashboardCustomerId", columns);
            Assert.Contains("DashboardMotFilter", columns);
            Assert.Contains("DashboardDateFrom", columns);
            Assert.Contains("DashboardDateTo", columns);
            Assert.Contains("IsSetupComplete", columns);
            await columnReader.DisposeAsync();

            command.CommandText = "SELECT name FROM pragma_table_info('Invoices')";
            columns.Clear();
            await using var invoiceColumnReader = await command.ExecuteReaderAsync();
            while (await invoiceColumnReader.ReadAsync()) columns.Add(invoiceColumnReader.GetString(0));
            Assert.Contains("InternalNotes", columns);
            await invoiceColumnReader.DisposeAsync();

            command.CommandText = """
                INSERT INTO Vehicles (Id, Registration, IsDeleted) VALUES (1, 'AB12 CDE', 1);
                INSERT INTO Vehicles (Id, Registration, IsDeleted) VALUES (2, 'AB12 CDE', 0);
                """;
            await command.ExecuteNonQueryAsync();
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private static async Task CreateLegacyDatabaseAsync(string path)
    {
        await using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE Invoices (Id INTEGER PRIMARY KEY, VatRate TEXT NOT NULL);
            CREATE TABLE InvoiceItems (Id INTEGER PRIMARY KEY, InvoiceId INTEGER NOT NULL, LineTotal TEXT NOT NULL);
            CREATE TABLE TemplateItems (Id INTEGER PRIMARY KEY);
            CREATE TABLE Vehicles (Id INTEGER PRIMARY KEY, Registration TEXT NOT NULL, IsDeleted INTEGER NOT NULL DEFAULT 0);
            CREATE UNIQUE INDEX IX_Vehicles_Registration ON Vehicles (Registration);
            CREATE TABLE BusinessSettings (Id INTEGER PRIMARY KEY, GarageName TEXT NOT NULL);
            INSERT INTO Invoices (Id, VatRate) VALUES (1, '20.0');
            INSERT INTO InvoiceItems (Id, InvoiceId, LineTotal) VALUES (1, 1, '100.0');
            """;
        await command.ExecuteNonQueryAsync();
    }
}

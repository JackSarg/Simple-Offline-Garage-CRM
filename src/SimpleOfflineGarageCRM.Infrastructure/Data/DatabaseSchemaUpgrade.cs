using Microsoft.EntityFrameworkCore;

namespace SimpleOfflineGarageCRM.Infrastructure.Data;

/// <summary>
/// Small compatibility upgrade for installations created before migrations were
/// introduced. This preserves existing invoices when line-level VAT is added.
/// </summary>
public static class DatabaseSchemaUpgrade
{
    public static async Task ApplyAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);
        try
        {
            var invoiceColumns = await GetColumnsAsync(connection, "InvoiceItems", cancellationToken);
            var needsInvoiceBackfill = false;

            if (!invoiceColumns.Contains("VatRate"))
            {
                await ExecuteAsync(connection,
                    "ALTER TABLE \"InvoiceItems\" ADD COLUMN \"VatRate\" TEXT NOT NULL DEFAULT '20.0';",
                    cancellationToken);
                needsInvoiceBackfill = true;
            }
            if (!invoiceColumns.Contains("VatAmount"))
            {
                await ExecuteAsync(connection,
                    "ALTER TABLE \"InvoiceItems\" ADD COLUMN \"VatAmount\" TEXT NOT NULL DEFAULT '0.0';",
                    cancellationToken);
                needsInvoiceBackfill = true;
            }
            if (!invoiceColumns.Contains("TotalAmount"))
            {
                await ExecuteAsync(connection,
                    "ALTER TABLE \"InvoiceItems\" ADD COLUMN \"TotalAmount\" TEXT NOT NULL DEFAULT '0.0';",
                    cancellationToken);
                needsInvoiceBackfill = true;
            }

            if (needsInvoiceBackfill)
            {
                await ExecuteAsync(connection, """
                    UPDATE "InvoiceItems"
                    SET "VatRate" = COALESCE(
                            (SELECT "VatRate" FROM "Invoices" WHERE "Invoices"."Id" = "InvoiceItems"."InvoiceId"),
                            20.0),
                        "VatAmount" = ROUND("LineTotal" * COALESCE(
                            (SELECT "VatRate" FROM "Invoices" WHERE "Invoices"."Id" = "InvoiceItems"."InvoiceId"),
                            20.0) / 100.0, 2),
                        "TotalAmount" = "LineTotal" + ROUND("LineTotal" * COALESCE(
                            (SELECT "VatRate" FROM "Invoices" WHERE "Invoices"."Id" = "InvoiceItems"."InvoiceId"),
                            20.0) / 100.0, 2);
                    """, cancellationToken);
            }

            var invoiceHeaderColumns = await GetColumnsAsync(connection, "Invoices", cancellationToken);
            if (invoiceHeaderColumns.Count > 0 && !invoiceHeaderColumns.Contains("InternalNotes"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"Invoices\" ADD COLUMN \"InternalNotes\" TEXT NULL;",
                    cancellationToken);

            var vehicleColumns = await GetColumnsAsync(connection, "Vehicles", cancellationToken);
            if (vehicleColumns.Contains("Registration") && vehicleColumns.Contains("IsDeleted"))
            {
                // A deleted vehicle must not permanently reserve its registration.
                // The partial index keeps active registrations unique while allowing a
                // replacement vehicle record to be created after a deletion.
                await ExecuteAsync(connection, "DROP INDEX IF EXISTS \"IX_Vehicles_Registration\";", cancellationToken);
                await ExecuteAsync(connection,
                    "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Vehicles_Registration\" ON \"Vehicles\" (\"Registration\") WHERE \"IsDeleted\" = 0;",
                    cancellationToken);
            }

            var templateColumns = await GetColumnsAsync(connection, "TemplateItems", cancellationToken);
            if (!templateColumns.Contains("VatRate"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"TemplateItems\" ADD COLUMN \"VatRate\" TEXT NOT NULL DEFAULT '20.0';",
                    cancellationToken);

            var templateHeaderColumns = await GetColumnsAsync(connection, "InvoiceTemplates", cancellationToken);
            if (templateHeaderColumns.Count > 0 && !templateHeaderColumns.Contains("WorkCarriedOut"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"InvoiceTemplates\" ADD COLUMN \"WorkCarriedOut\" TEXT NULL;",
                    cancellationToken);

            var settingsColumns = await GetColumnsAsync(connection, "BusinessSettings", cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("InvoiceHeaderTitle"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"InvoiceHeaderTitle\" TEXT NULL;",
                    cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("ServiceOfferings"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"ServiceOfferings\" TEXT NULL;",
                    cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("MobileNumber"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"MobileNumber\" TEXT NULL;",
                    cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("DefaultMotPrice"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"DefaultMotPrice\" TEXT NOT NULL DEFAULT '58.0';",
                    cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("VatNumber"))
                await ExecuteAsync(connection, "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"VatNumber\" TEXT NULL;", cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("PaymentRecipientName"))
                await ExecuteAsync(connection, "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"PaymentRecipientName\" TEXT NULL;", cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("BacsName"))
                await ExecuteAsync(connection, "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"BacsName\" TEXT NULL;", cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("BankAccountNumber"))
                await ExecuteAsync(connection, "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"BankAccountNumber\" TEXT NULL;", cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("BankSortCode"))
                await ExecuteAsync(connection, "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"BankSortCode\" TEXT NULL;", cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("DashboardTimeRange"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"DashboardTimeRange\" TEXT NOT NULL DEFAULT 'ThisMonth';",
                    cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("DashboardCustomerId"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"DashboardCustomerId\" INTEGER NULL;",
                    cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("DashboardMotFilter"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"DashboardMotFilter\" TEXT NOT NULL DEFAULT 'Due';",
                    cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("DashboardDateFrom"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"DashboardDateFrom\" TEXT NULL;",
                    cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("DashboardDateTo"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"DashboardDateTo\" TEXT NULL;",
                    cancellationToken);
            if (settingsColumns.Count > 0 && !settingsColumns.Contains("IsSetupComplete"))
                await ExecuteAsync(connection,
                    "ALTER TABLE \"BusinessSettings\" ADD COLUMN \"IsSetupComplete\" INTEGER NOT NULL DEFAULT 0;",
                    cancellationToken);
        }
        finally
        {
            await connection.CloseAsync();
        }
    }

    private static async Task<HashSet<string>> GetColumnsAsync(
        System.Data.Common.DbConnection connection,
        string table,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info(\"{table}\");";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (await reader.ReadAsync(cancellationToken))
            columns.Add(reader.GetString(1));
        return columns;
    }

    private static async Task ExecuteAsync(
        System.Data.Common.DbConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

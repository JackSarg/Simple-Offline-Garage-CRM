using System.Text.Json;
using System.Text.Json.Serialization;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Domain.Entities;
using SimpleOfflineGarageCRM.Domain.Enums;
using SimpleOfflineGarageCRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace SimpleOfflineGarageCRM.Infrastructure.Services;

public sealed class DataBackupService(IDbContextFactory<AppDbContext> dbFactory) : IDataBackupService
{
    private const int CurrentFormatVersion = 1;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<DataTransferResultDto> ExportAsync(string filePath, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var invoices = await db.Invoices.AsNoTracking().Include(i => i.Items).OrderBy(i => i.Id).ToListAsync(cancellationToken);
        var referencedVehicleIds = invoices.Select(i => i.VehicleId).ToHashSet();
        var vehicles = await db.Vehicles.IgnoreQueryFilters().AsNoTracking()
            .Where(v => !v.IsDeleted || referencedVehicleIds.Contains(v.Id))
            .OrderBy(v => v.Id).ToListAsync(cancellationToken);
        var referencedCustomerIds = invoices.Select(i => i.CustomerId)
            .Concat(vehicles.Select(v => v.CustomerId)).ToHashSet();
        var customers = await db.Customers.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted || referencedCustomerIds.Contains(c.Id))
            .OrderBy(c => c.Id).ToListAsync(cancellationToken);

        var backup = new GarageDataBackup
        {
            FormatVersion = CurrentFormatVersion,
            ExportedAtUtc = DateTime.UtcNow,
            Customers = customers.Select(BackupCustomer.FromEntity).ToList(),
            Vehicles = vehicles.Select(BackupVehicle.FromEntity).ToList(),
            Invoices = invoices.Select(BackupInvoice.FromEntity).ToList()
        };

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, backup, JsonOptions, cancellationToken);
        return new(customers.Count, vehicles.Count, invoices.Count, filePath);
    }

    public async Task<DataTransferResultDto> ImportAsync(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(filePath);
        var backup = await JsonSerializer.DeserializeAsync<GarageDataBackup>(stream, JsonOptions, cancellationToken)
            ?? throw new InvalidDataException("The selected backup is empty or invalid.");
        backup.Customers ??= [];
        backup.Vehicles ??= [];
        backup.Invoices ??= [];
        foreach (var invoice in backup.Invoices) invoice.Items ??= [];
        RepairMissingLinks(backup);
        Validate(backup);

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.InvoiceItems.ExecuteDeleteAsync(cancellationToken);
            await db.Invoices.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await db.Vehicles.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await db.Customers.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            db.Customers.AddRange(backup.Customers.Select(x => x.ToEntity()));
            await db.SaveChangesAsync(cancellationToken);
            db.Vehicles.AddRange(backup.Vehicles.Select(x => x.ToEntity()));
            await db.SaveChangesAsync(cancellationToken);
            db.Invoices.AddRange(backup.Invoices.Select(x => x.ToEntity()));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return new(backup.Customers.Count, backup.Vehicles.Count, backup.Invoices.Count, filePath);
    }

    private static void Validate(GarageDataBackup backup)
    {
        if (backup.FormatVersion != CurrentFormatVersion)
            throw new InvalidDataException($"Backup format {backup.FormatVersion} is not supported by this version of the app.");
        if (backup.Customers.GroupBy(x => x.Id).Any(g => g.Key <= 0 || g.Count() > 1))
            throw new InvalidDataException("The backup contains invalid or duplicate customer IDs.");
        if (backup.Vehicles.GroupBy(x => x.Id).Any(g => g.Key <= 0 || g.Count() > 1) ||
            backup.Vehicles.GroupBy(x => x.Registration, StringComparer.OrdinalIgnoreCase).Any(g => string.IsNullOrWhiteSpace(g.Key) || g.Count() > 1))
            throw new InvalidDataException("The backup contains invalid or duplicate vehicles.");
        if (backup.Invoices.GroupBy(x => x.Id).Any(g => g.Key <= 0 || g.Count() > 1) ||
            backup.Invoices.GroupBy(x => x.InvoiceNumber, StringComparer.OrdinalIgnoreCase).Any(g => string.IsNullOrWhiteSpace(g.Key) || g.Count() > 1))
            throw new InvalidDataException("The backup contains invalid or duplicate invoices.");

        var customerIds = backup.Customers.Select(x => x.Id).ToHashSet();
        var vehicleIds = backup.Vehicles.Select(x => x.Id).ToHashSet();
        if (backup.Vehicles.Any(x => !customerIds.Contains(x.CustomerId)) ||
            backup.Invoices.Any(x => !customerIds.Contains(x.CustomerId) || !vehicleIds.Contains(x.VehicleId)))
            throw new InvalidDataException("The backup contains records with missing customer or vehicle links.");
    }

    private static void RepairMissingLinks(GarageDataBackup backup)
    {
        var customerIds = backup.Customers.Select(x => x.Id).ToHashSet();
        var missingCustomerIds = backup.Vehicles.Select(x => x.CustomerId)
            .Concat(backup.Invoices.Select(x => x.CustomerId))
            .Where(id => id > 0 && !customerIds.Contains(id))
            .Distinct();
        foreach (var id in missingCustomerIds)
            backup.Customers.Add(new BackupCustomer(id, "Recovered", $"Customer {id}", null, null, null, null,
                "Recovered during backup import because the original customer had been deleted."));

        var vehicleIds = backup.Vehicles.Select(x => x.Id).ToHashSet();
        foreach (var invoice in backup.Invoices.Where(x => x.VehicleId > 0 && !vehicleIds.Contains(x.VehicleId)).GroupBy(x => x.VehicleId))
        {
            var ownerId = invoice.First().CustomerId;
            backup.Vehicles.Add(new BackupVehicle(invoice.Key, ownerId, $"RECOVERED-{invoice.Key}",
                "Recovered", "Vehicle", null, null, null, FuelType.Petrol, null,
                "Recovered during backup import because the original vehicle had been deleted.", null));
            vehicleIds.Add(invoice.Key);
        }
    }

    private sealed class GarageDataBackup
    {
        public int FormatVersion { get; set; }
        public DateTime ExportedAtUtc { get; set; }
        public List<BackupCustomer> Customers { get; set; } = [];
        public List<BackupVehicle> Vehicles { get; set; } = [];
        public List<BackupInvoice> Invoices { get; set; } = [];
    }

    private sealed record BackupCustomer(int Id, string FirstName, string LastName, string? Address, string? Postcode, string? PhoneNumber, string? Email, string? Notes)
    {
        public static BackupCustomer FromEntity(Customer x) => new(x.Id, x.FirstName, x.LastName, x.Address, x.Postcode, x.PhoneNumber, x.Email, x.Notes);
        public Customer ToEntity() => new() { Id = Id, FirstName = FirstName, LastName = LastName, Address = Address, Postcode = Postcode, PhoneNumber = PhoneNumber, Email = Email, Notes = Notes };
    }

    private sealed record BackupVehicle(int Id, int CustomerId, string Registration, string Make, string Model, int? Year, string? Colour, string? EngineSize, FuelType FuelType, DateTime? MotExpiryDate, string? ServiceNotes, int? CurrentMileage)
    {
        public static BackupVehicle FromEntity(Vehicle x) => new(x.Id, x.CustomerId, x.Registration, x.Make, x.Model, x.Year, x.Colour, x.EngineSize, x.FuelType, x.MotExpiryDate, x.ServiceNotes, x.CurrentMileage);
        public Vehicle ToEntity() => new() { Id = Id, CustomerId = CustomerId, Registration = Registration, Make = Make, Model = Model, Year = Year, Colour = Colour, EngineSize = EngineSize, FuelType = FuelType, MotExpiryDate = MotExpiryDate, ServiceNotes = ServiceNotes, CurrentMileage = CurrentMileage };
    }

    private sealed record BackupInvoice(int Id, string InvoiceNumber, int CustomerId, int VehicleId, DateTime Date, int? MileageAtService, string? WorkCarriedOut, decimal SubTotal, decimal VatRate, decimal VatAmount, decimal TotalAmount, PaymentStatus PaymentStatus, PaymentMethod? PaymentMethod, string? Notes, string? InternalNotes, List<BackupInvoiceItem> Items)
    {
        public List<BackupInvoiceItem> Items { get; set; } = Items;
        public static BackupInvoice FromEntity(Invoice x) => new(x.Id, x.InvoiceNumber, x.CustomerId, x.VehicleId, x.Date, x.MileageAtService, x.WorkCarriedOut, x.SubTotal, x.VatRate, x.VatAmount, x.TotalAmount, x.PaymentStatus, x.PaymentMethod, x.Notes, x.InternalNotes, x.Items.Select(BackupInvoiceItem.FromEntity).ToList());
        public Invoice ToEntity() => new() { Id = Id, InvoiceNumber = InvoiceNumber, CustomerId = CustomerId, VehicleId = VehicleId, Date = Date, MileageAtService = MileageAtService, WorkCarriedOut = WorkCarriedOut, SubTotal = SubTotal, VatRate = VatRate, VatAmount = VatAmount, TotalAmount = TotalAmount, PaymentStatus = PaymentStatus, PaymentMethod = PaymentMethod, Notes = Notes, InternalNotes = InternalNotes, PdfFilePath = null, Items = Items.Select(x => x.ToEntity()).ToList() };
    }

    private sealed record BackupInvoiceItem(InvoiceItemType ItemType, string Description, decimal Quantity, decimal UnitPrice, decimal LineTotal, decimal VatRate, decimal VatAmount, decimal TotalAmount)
    {
        public static BackupInvoiceItem FromEntity(InvoiceItem x) => new(x.ItemType, x.Description, x.Quantity, x.UnitPrice, x.LineTotal, x.VatRate, x.VatAmount, x.TotalAmount);
        public InvoiceItem ToEntity() => new() { ItemType = ItemType, Description = Description, Quantity = Quantity, UnitPrice = UnitPrice, LineTotal = LineTotal, VatRate = VatRate, VatAmount = VatAmount, TotalAmount = TotalAmount };
    }
}

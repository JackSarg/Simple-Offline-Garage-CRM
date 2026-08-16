using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Application.Services;
using SimpleOfflineGarageCRM.Domain.Entities;
using SimpleOfflineGarageCRM.Domain.Enums;
using SimpleOfflineGarageCRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace SimpleOfflineGarageCRM.Infrastructure.Services;

public class InvoiceService : IInvoiceService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public InvoiceService(IDbContextFactory<AppDbContext> dbFactory)
        => _dbFactory = dbFactory;

    public async Task<IReadOnlyList<InvoiceDto>> GetAllAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var list = await db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Vehicle)
            .Include(i => i.Items)
            .OrderByDescending(i => i.Date)
            .ThenByDescending(i => i.CreatedAt)
            .ToListAsync();
        return list.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<InvoiceDto>> GetAllForArchiveAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var list = await db.Invoices
            .IgnoreQueryFilters()
            .Where(i => !i.IsDeleted)
            .Include(i => i.Customer)
            .Include(i => i.Vehicle)
            .Include(i => i.Items)
            .OrderByDescending(i => i.Date)
            .ThenByDescending(i => i.CreatedAt)
            .ToListAsync();
        return list.Select(MapToDto).ToList();
    }

    public async Task<InvoiceDto?> GetByIdAsync(int id)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = await db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Vehicle)
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id);
        return entity is null ? null : MapToDto(entity);
    }

    public async Task<IReadOnlyList<InvoiceDto>> SearchAsync(string query)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var q = query.ToLower().Trim();
        var list = await db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Vehicle)
            .Include(i => i.Items)
            .Where(i => i.InvoiceNumber.ToLower().Contains(q)
                     || i.Customer.FirstName.ToLower().Contains(q)
                     || i.Customer.LastName.ToLower().Contains(q)
                     || i.Vehicle.Registration.ToLower().Contains(q))
            .OrderByDescending(i => i.Date)
            .ToListAsync();
        return list.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<InvoiceDto>> GetFilteredAsync(InvoiceFilterDto filter)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var query = db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Vehicle)
            .Include(i => i.Items)
            .AsQueryable();

        if (filter.CustomerId.HasValue)
        {
            query = query.Where(i => i.CustomerId == filter.CustomerId.Value);
        }
        else if (!string.IsNullOrWhiteSpace(filter.CustomerName))
        {
            var q = filter.CustomerName.ToLower();
            query = query.Where(i => (i.Customer.FirstName + " " + i.Customer.LastName).ToLower().Contains(q));
        }
        if (!string.IsNullOrWhiteSpace(filter.Registration))
            query = query.Where(i => i.Vehicle.Registration.ToLower().Contains(filter.Registration.ToLower()));
        if (!string.IsNullOrWhiteSpace(filter.InvoiceNumber))
            query = query.Where(i => i.InvoiceNumber.ToLower().Contains(filter.InvoiceNumber.ToLower()));
        if (filter.DateFrom.HasValue)
            query = query.Where(i => i.Date >= filter.DateFrom.Value);
        if (filter.DateTo.HasValue)
            query = query.Where(i => i.Date <= filter.DateTo.Value);
        if (filter.PaymentStatus.HasValue)
            query = query.Where(i => i.PaymentStatus == filter.PaymentStatus.Value);

        var list = await query.OrderByDescending(i => i.Date).ToListAsync();
        return list.Select(MapToDto).ToList();
    }

    public async Task<InvoiceDto> AddAsync(InvoiceDto dto)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        PrepareForSave(dto);
        var entity = MapToEntity(dto);
        db.Invoices.Add(entity);

        if (dto.Items.Any(item => item.ItemType == InvoiceItemType.MOT)
            || dto.MileageAtService is > 0)
        {
            var vehicle = await db.Vehicles.FirstOrDefaultAsync(v => v.Id == dto.VehicleId);
            if (vehicle is not null)
            {
                if (dto.Items.Any(item => item.ItemType == InvoiceItemType.MOT))
                    vehicle.MotExpiryDate = dto.Date.Date.AddYears(1);
                if (dto.MileageAtService is > 0)
                    vehicle.CurrentMileage = dto.MileageAtService;
            }
        }

        await db.SaveChangesAsync();

        var loaded = await db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Vehicle)
            .Include(i => i.Items)
            .FirstAsync(i => i.Id == entity.Id);
        return MapToDto(loaded);
    }

    public async Task UpdateAsync(InvoiceDto dto)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        PrepareForSave(dto);
        var entity = await db.Invoices
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == dto.Id)
            ?? throw new KeyNotFoundException($"Invoice ID {dto.Id} not found.");

        entity.CustomerId = dto.CustomerId;
        entity.VehicleId = dto.VehicleId;
        entity.Date = dto.Date;
        entity.MileageAtService = dto.MileageAtService;
        entity.WorkCarriedOut = dto.WorkCarriedOut;
        entity.SubTotal = dto.SubTotal;
        entity.VatRate = dto.VatRate;
        entity.VatAmount = dto.VatAmount;
        entity.TotalAmount = dto.TotalAmount;
        entity.PaymentStatus = dto.PaymentStatus;
        entity.PaymentMethod = dto.PaymentMethod;
        entity.Notes = dto.Notes;
        entity.InternalNotes = dto.InternalNotes;

        if (dto.Items.Any(item => item.ItemType == InvoiceItemType.MOT)
            || dto.MileageAtService is > 0)
        {
            var vehicle = await db.Vehicles.FirstOrDefaultAsync(v => v.Id == dto.VehicleId);
            if (vehicle is not null)
            {
                if (dto.Items.Any(item => item.ItemType == InvoiceItemType.MOT))
                    vehicle.MotExpiryDate = dto.Date.Date.AddYears(1);
                if (dto.MileageAtService is > 0)
                    vehicle.CurrentMileage = dto.MileageAtService;
            }
        }

        // Replace all items
        entity.Items.Clear();
        foreach (var item in dto.Items)
            entity.Items.Add(new InvoiceItem
            {
                ItemType = item.ItemType,
                Description = item.Description,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineTotal,
                VatRate = item.VatRate,
                VatAmount = item.VatAmount,
                TotalAmount = item.TotalAmount
            });

        await db.SaveChangesAsync();
    }

    public async Task SetPdfFilePathAsync(int id, string filePath)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = await db.Invoices.FindAsync(id)
            ?? throw new KeyNotFoundException($"Invoice ID {id} not found.");
        entity.PdfFilePath = filePath;
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = await db.Invoices.FindAsync(id)
            ?? throw new KeyNotFoundException($"Invoice ID {id} not found.");
        entity.IsDeleted = true;
        await db.SaveChangesAsync();
    }

    public async Task<InvoiceDto> DuplicateAsync(int id)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var source = await db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Vehicle)
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id)
            ?? throw new KeyNotFoundException($"Invoice ID {id} not found.");

        var newNumber = await GenerateNextNumberAsync(db);
        var duplicate = new Invoice
        {
            InvoiceNumber = newNumber,
            CustomerId = source.CustomerId,
            VehicleId = source.VehicleId,
            Date = DateTime.Today,
            MileageAtService = source.MileageAtService,
            WorkCarriedOut = source.WorkCarriedOut,
            SubTotal = source.SubTotal,
            VatRate = source.VatRate,
            VatAmount = source.VatAmount,
            TotalAmount = source.TotalAmount,
            PaymentStatus = PaymentStatus.Unpaid,
            Notes = source.Notes,
            InternalNotes = source.InternalNotes,
            Items = source.Items.Select(i => new InvoiceItem
            {
                ItemType = i.ItemType,
                Description = i.Description,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                LineTotal = i.LineTotal,
                VatRate = i.VatRate,
                VatAmount = i.VatAmount,
                TotalAmount = i.TotalAmount
            }).ToList()
        };

        db.Invoices.Add(duplicate);
        await db.SaveChangesAsync();

        var loaded = await db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Vehicle)
            .Include(i => i.Items)
            .FirstAsync(i => i.Id == duplicate.Id);
        return MapToDto(loaded);
    }

    public async Task<string> GenerateNextInvoiceNumberAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await GenerateNextNumberAsync(db);
    }

    private static async Task<string> GenerateNextNumberAsync(AppDbContext db)
    {
        var settings = await db.BusinessSettings.FindAsync(1);
        var prefix = settings?.InvoiceNumberPrefix ?? "INV";

        var allNumbers = await db.Invoices
            .IgnoreQueryFilters()
            .Select(i => i.InvoiceNumber)
            .ToListAsync();

        var maxNum = allNumbers
            .Select(n =>
            {
                var parts = n.Split('-');
                return parts.Length == 2 && int.TryParse(parts[1], out var num) ? num : 0;
            })
            .DefaultIfEmpty(0)
            .Max();

        return $"{prefix}-{(maxNum + 1):D3}";
    }

    private static void PrepareForSave(InvoiceDto dto)
    {
        // This is a final data-integrity boundary, not just UI validation.  UpdateAsync
        // replaces the tracked child collection, so accepting an unexpectedly empty
        // DTO here would permanently delete every line from an existing invoice.
        if (dto.Items is null || dto.Items.Count == 0)
            throw new InvalidOperationException("An invoice must contain at least one line item.");

        foreach (var item in dto.Items)
            InvoiceCalculator.Recalculate(item);

        var totals = InvoiceCalculator.Calculate(dto.Items);
        dto.SubTotal = totals.NetAmount;
        dto.VatAmount = totals.VatAmount;
        dto.TotalAmount = totals.GrossAmount;
    }

    // ── Mapping ───────────────────────────────────────────────────────────────

    private static InvoiceDto MapToDto(Invoice i) => new()
    {
        Id = i.Id,
        InvoiceNumber = i.InvoiceNumber,
        CustomerId = i.CustomerId,
        CustomerName = i.Customer?.FullName ?? string.Empty,
        CustomerFirstName = i.Customer?.FirstName ?? string.Empty,
        CustomerLastName = i.Customer?.LastName ?? string.Empty,
        CustomerAddress = BuildAddress(i.Customer),
        CustomerPhone = i.Customer?.PhoneNumber ?? string.Empty,
        CustomerEmail = i.Customer?.Email ?? string.Empty,
        VehicleId = i.VehicleId,
        Registration = i.Vehicle?.Registration ?? string.Empty,
        VehicleDescription = BuildVehicleDescription(i.Vehicle),
        Date = i.Date,
        MileageAtService = i.MileageAtService,
        WorkCarriedOut = i.WorkCarriedOut,
        SubTotal = i.SubTotal,
        VatRate = i.VatRate,
        VatAmount = i.VatAmount,
        TotalAmount = i.TotalAmount,
        PaymentStatus = i.PaymentStatus,
        PaymentMethod = i.PaymentMethod,
        PdfFilePath = i.PdfFilePath,
        Notes = i.Notes,
        InternalNotes = i.InternalNotes,
        CreatedAt = i.CreatedAt,
        Items = i.Items.Select(ii => new InvoiceItemDto
        {
            Id = ii.Id,
            InvoiceId = ii.InvoiceId,
            ItemType = ii.ItemType,
            Description = ii.Description,
            Quantity = ii.Quantity,
            UnitPrice = ii.UnitPrice,
            LineTotal = ii.LineTotal,
            VatRate = ii.VatRate,
            VatAmount = ii.VatAmount,
            TotalAmount = ii.TotalAmount
        }).ToList()
    };

    private static Invoice MapToEntity(InvoiceDto dto) => new()
    {
        InvoiceNumber = dto.InvoiceNumber,
        CustomerId = dto.CustomerId,
        VehicleId = dto.VehicleId,
        Date = dto.Date,
        MileageAtService = dto.MileageAtService,
        WorkCarriedOut = dto.WorkCarriedOut,
        SubTotal = dto.SubTotal,
        VatRate = dto.VatRate,
        VatAmount = dto.VatAmount,
        TotalAmount = dto.TotalAmount,
        PaymentStatus = dto.PaymentStatus,
        PaymentMethod = dto.PaymentMethod,
        Notes = dto.Notes,
        InternalNotes = dto.InternalNotes,
        Items = dto.Items.Select(i => new InvoiceItem
        {
            ItemType = i.ItemType,
            Description = i.Description,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            LineTotal = i.LineTotal,
            VatRate = i.VatRate,
            VatAmount = i.VatAmount,
            TotalAmount = i.TotalAmount
        }).ToList()
    };

    private static string BuildAddress(Customer? c)
    {
        if (c is null) return string.Empty;
        return string.Join(", ", new[] { c.Address, c.Postcode }.Where(p => !string.IsNullOrWhiteSpace(p)));
    }

    private static string BuildVehicleDescription(Vehicle? v)
    {
        if (v is null) return string.Empty;
        return string.Join(" ", new[] { v.Year?.ToString(), v.Make, v.Model, v.Colour }
            .Where(p => !string.IsNullOrWhiteSpace(p)));
    }
}

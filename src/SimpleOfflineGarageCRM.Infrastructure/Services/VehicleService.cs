using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Domain.Entities;
using SimpleOfflineGarageCRM.Domain.Enums;
using SimpleOfflineGarageCRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace SimpleOfflineGarageCRM.Infrastructure.Services;

/// <summary>
/// Handles all vehicle data operations.
/// Registration lookups are case-insensitive; all registrations are stored
/// uppercased to ensure uniqueness consistency.
/// </summary>
public class VehicleService : IVehicleService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public VehicleService(IDbContextFactory<AppDbContext> dbFactory)
        => _dbFactory = dbFactory;

    public async Task<IReadOnlyList<VehicleDto>> GetAllAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Vehicles
            .Include(v => v.Customer)
            .OrderBy(v => v.Registration)
            .Select(v => MapToDto(v))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<VehicleDto>> GetByCustomerAsync(int customerId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Vehicles
            .Include(v => v.Customer)
            .Where(v => v.CustomerId == customerId)
            .OrderBy(v => v.Registration)
            .Select(v => MapToDto(v))
            .ToListAsync();
    }

    public async Task<VehicleDto?> GetByRegistrationAsync(string registration)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var reg = registration.Trim().ToUpper();
        var entity = await db.Vehicles
            .Include(v => v.Customer)
            .FirstOrDefaultAsync(v => v.Registration == reg);
        return entity is null ? null : MapToDto(entity);
    }

    public async Task<IReadOnlyList<VehicleDto>> SearchAsync(string query)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var q = query.ToLower().Trim();

        return await db.Vehicles
            .Include(v => v.Customer)
            .Where(v => v.Registration.ToLower().Contains(q)
                     || v.Make.ToLower().Contains(q)
                     || v.Model.ToLower().Contains(q)
                     || (v.Colour != null && v.Colour.ToLower().Contains(q))
                     || v.Customer.FirstName.ToLower().Contains(q)
                     || v.Customer.LastName.ToLower().Contains(q)
                     || (v.Customer.FirstName + " " + v.Customer.LastName).ToLower().Contains(q)
                     || (v.Customer.LastName + " " + v.Customer.FirstName).ToLower().Contains(q))
            .OrderBy(v => v.Registration)
            .Select(v => MapToDto(v))
            .ToListAsync();
    }

    public async Task<VehicleDto> AddAsync(VehicleDto dto)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = MapToEntity(dto);
        db.Vehicles.Add(entity);
        await db.SaveChangesAsync();

        // Reload with Customer so CustomerName is populated in the returned DTO
        var loaded = await db.Vehicles
            .Include(v => v.Customer)
            .FirstAsync(v => v.Id == entity.Id);
        return MapToDto(loaded);
    }

    public async Task UpdateAsync(VehicleDto dto)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = await db.Vehicles.FindAsync(dto.Id)
            ?? throw new KeyNotFoundException($"Vehicle ID {dto.Id} not found.");

        entity.CustomerId = dto.CustomerId;
        entity.Registration = NormaliseRegistration(dto.Registration);
        entity.Make = dto.Make.Trim();
        entity.Model = dto.Model.Trim();
        entity.Year = dto.Year;
        entity.Colour = dto.Colour;
        entity.EngineSize = dto.EngineSize;
        entity.FuelType = dto.FuelType;
        entity.MotExpiryDate = dto.MotExpiryDate;
        entity.CurrentMileage = dto.CurrentMileage;
        entity.ServiceNotes = dto.ServiceNotes;

        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = await db.Vehicles.FindAsync(id)
            ?? throw new KeyNotFoundException($"Vehicle ID {id} not found.");

        entity.IsDeleted = true;
        await db.SaveChangesAsync();
    }

    // ── Mapping ───────────────────────────────────────────────────────────────

    private static VehicleDto MapToDto(Vehicle v) => new()
    {
        Id = v.Id,
        CustomerId = v.CustomerId,
        CustomerName = v.Customer?.FullName ?? string.Empty,
        Registration = v.Registration,
        Make = v.Make,
        Model = v.Model,
        Year = v.Year,
        Colour = v.Colour,
        EngineSize = v.EngineSize,
        FuelType = v.FuelType,
        MotExpiryDate = v.MotExpiryDate,
        ServiceNotes = v.ServiceNotes,
        CurrentMileage = v.CurrentMileage
    };

    private static Vehicle MapToEntity(VehicleDto dto) => new()
    {
        CustomerId = dto.CustomerId,
        Registration = NormaliseRegistration(dto.Registration),
        Make = dto.Make.Trim(),
        Model = dto.Model.Trim(),
        Year = dto.Year,
        Colour = dto.Colour,
        EngineSize = dto.EngineSize,
        FuelType = dto.FuelType,
        MotExpiryDate = dto.MotExpiryDate,
        CurrentMileage = dto.CurrentMileage,
        ServiceNotes = dto.ServiceNotes
    };

    private static string NormaliseRegistration(string value) =>
        value.Trim().ToUpperInvariant();
}

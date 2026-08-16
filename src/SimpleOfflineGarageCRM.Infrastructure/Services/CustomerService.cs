using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Domain.Entities;
using SimpleOfflineGarageCRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace SimpleOfflineGarageCRM.Infrastructure.Services;

/// <summary>
/// Handles all customer data operations.
/// Each method creates its own short-lived DbContext to avoid
/// cross-operation tracking issues common in desktop apps.
/// </summary>
public class CustomerService : ICustomerService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public CustomerService(IDbContextFactory<AppDbContext> dbFactory)
        => _dbFactory = dbFactory;

    public async Task<IReadOnlyList<CustomerDto>> GetAllAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Customers
            .OrderBy(c => c.FirstName).ThenBy(c => c.LastName)
            .Select(c => MapToDto(c))
            .ToListAsync();
    }

    public async Task<CustomerDto?> GetByIdAsync(int id)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = await db.Customers.FindAsync(id);
        return entity is null ? null : MapToDto(entity);
    }

    public async Task<IReadOnlyList<CustomerDto>> SearchAsync(string query)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var q = query.ToLower().Trim();

        return await db.Customers
            .Where(c => c.FirstName.ToLower().Contains(q)
                     || c.LastName.ToLower().Contains(q)
                     || (c.FirstName + " " + c.LastName).ToLower().Contains(q)
                     || (c.LastName + " " + c.FirstName).ToLower().Contains(q)
                     || (c.PhoneNumber != null && c.PhoneNumber.Contains(q))
                     || (c.Email != null && c.Email.ToLower().Contains(q))
                     || (c.Postcode != null && c.Postcode.ToLower().Contains(q)))
            .OrderBy(c => c.FirstName).ThenBy(c => c.LastName)
            .Select(c => MapToDto(c))
            .ToListAsync();
    }

    public async Task<CustomerDto> AddAsync(CustomerDto dto)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        await ThrowIfDuplicateAsync(db, dto);
        var entity = MapToEntity(dto);
        db.Customers.Add(entity);
        await db.SaveChangesAsync();
        return MapToDto(entity);
    }

    public async Task UpdateAsync(CustomerDto dto)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = await db.Customers.FindAsync(dto.Id)
            ?? throw new KeyNotFoundException($"Customer ID {dto.Id} not found.");

        await ThrowIfDuplicateAsync(db, dto, dto.Id);

        entity.FirstName = dto.FirstName;
        entity.LastName = dto.LastName;
        entity.Address = dto.Address;
        entity.Postcode = dto.Postcode;
        entity.PhoneNumber = dto.PhoneNumber;
        entity.Email = dto.Email;
        entity.Notes = dto.Notes;

        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = await db.Customers.FindAsync(id)
            ?? throw new KeyNotFoundException($"Customer ID {id} not found.");

        entity.IsDeleted = true;
        await db.SaveChangesAsync();
    }

    // ── Mapping ───────────────────────────────────────────────────────────────

    private static CustomerDto MapToDto(Customer c) => new()
    {
        Id = c.Id,
        FirstName = c.FirstName,
        LastName = c.LastName,
        Address = c.Address,
        Postcode = c.Postcode,
        PhoneNumber = c.PhoneNumber,
        Email = c.Email,
        Notes = c.Notes,
        CreatedAt = c.CreatedAt
    };

    private static Customer MapToEntity(CustomerDto dto) => new()
    {
        FirstName = dto.FirstName,
        LastName = dto.LastName,
        Address = dto.Address,
        Postcode = dto.Postcode,
        PhoneNumber = dto.PhoneNumber,
        Email = dto.Email,
        Notes = dto.Notes
    };

    private static async Task ThrowIfDuplicateAsync(AppDbContext db, CustomerDto dto, int? excludeId = null)
    {
        var firstName = dto.FirstName.Trim();
        var lastName = dto.LastName.Trim();
        var email = NormaliseEmail(dto.Email);
        var phone = NormalisePhone(dto.PhoneNumber);

        var customers = await db.Customers.AsNoTracking().ToListAsync();
        var duplicate = customers.FirstOrDefault(customer =>
            (!excludeId.HasValue || customer.Id != excludeId.Value)
            && (string.Equals(customer.FirstName.Trim(), firstName, StringComparison.OrdinalIgnoreCase)
                && string.Equals(customer.LastName.Trim(), lastName, StringComparison.OrdinalIgnoreCase)
                || (email is not null && NormaliseEmail(customer.Email) == email)
                || (phone is not null && NormalisePhone(customer.PhoneNumber) == phone)));

        if (duplicate is not null)
            throw new InvalidOperationException(
                $"A matching customer already exists: {duplicate.FirstName} {duplicate.LastName}. " +
                "Use the existing customer record instead of creating another one.");
    }

    private static string? NormaliseEmail(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private static string? NormalisePhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var digits = new string(value.Where(char.IsDigit).ToArray());
        return string.IsNullOrEmpty(digits) ? null : digits;
    }
}

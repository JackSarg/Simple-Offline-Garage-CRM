using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Domain.Entities;
using SimpleOfflineGarageCRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace SimpleOfflineGarageCRM.Infrastructure.Services;

public class TemplateService : ITemplateService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public TemplateService(IDbContextFactory<AppDbContext> dbFactory)
        => _dbFactory = dbFactory;

    public async Task<IReadOnlyList<TemplateDto>> GetAllAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var list = await db.InvoiceTemplates
            .Include(t => t.Items)
            .OrderBy(t => t.Name)
            .ToListAsync();
        return list.Select(MapToDto).ToList();
    }

    public async Task<TemplateDto?> GetByIdAsync(int id)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = await db.InvoiceTemplates
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == id);
        return entity is null ? null : MapToDto(entity);
    }

    public async Task<TemplateDto> AddAsync(TemplateDto dto)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = MapToEntity(dto);
        db.InvoiceTemplates.Add(entity);
        await db.SaveChangesAsync();

        var loaded = await db.InvoiceTemplates
            .Include(t => t.Items)
            .FirstAsync(t => t.Id == entity.Id);
        return MapToDto(loaded);
    }

    public async Task UpdateAsync(TemplateDto dto)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = await db.InvoiceTemplates
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == dto.Id)
            ?? throw new KeyNotFoundException($"Template ID {dto.Id} not found.");

        entity.Name = dto.Name;
        entity.Description = dto.Description;
        entity.WorkCarriedOut = dto.WorkCarriedOut;
        entity.Items.Clear();
        foreach (var item in dto.Items)
            entity.Items.Add(new TemplateItem
            {
                ItemType = item.ItemType,
                Description = item.Description,
                Quantity = item.Quantity,
                DefaultUnitPrice = item.DefaultUnitPrice,
                VatRate = item.VatRate
            });

        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var entity = await db.InvoiceTemplates.FindAsync(id)
            ?? throw new KeyNotFoundException($"Template ID {id} not found.");
        entity.IsDeleted = true;
        await db.SaveChangesAsync();
    }

    public async Task<InvoiceDto> LoadIntoNewInvoiceAsync(int templateId)
    {
        var template = await GetByIdAsync(templateId)
            ?? throw new KeyNotFoundException($"Template ID {templateId} not found.");

        return new InvoiceDto
        {
            WorkCarriedOut = template.WorkCarriedOut,
            Items = template.Items.Select(ti => new InvoiceItemDto
            {
                ItemType = ti.ItemType,
                Description = ti.Description,
                Quantity = ti.Quantity,
                UnitPrice = ti.DefaultUnitPrice,
                LineTotal = ti.Quantity * ti.DefaultUnitPrice,
                VatRate = ti.VatRate,
                VatAmount = Math.Round(ti.Quantity * ti.DefaultUnitPrice * ti.VatRate / 100m, 2, MidpointRounding.AwayFromZero),
                TotalAmount = ti.Quantity * ti.DefaultUnitPrice
                    + Math.Round(ti.Quantity * ti.DefaultUnitPrice * ti.VatRate / 100m, 2, MidpointRounding.AwayFromZero)
            }).ToList()
        };
    }

    // ── Mapping ───────────────────────────────────────────────────────────────

    private static TemplateDto MapToDto(InvoiceTemplate t) => new()
    {
        Id = t.Id,
        Name = t.Name,
        Description = t.Description,
        WorkCarriedOut = t.WorkCarriedOut,
        Items = t.Items.Select(ti => new TemplateItemDto
        {
            Id = ti.Id,
            TemplateId = ti.TemplateId,
            ItemType = ti.ItemType,
            Description = ti.Description,
            Quantity = ti.Quantity,
            DefaultUnitPrice = ti.DefaultUnitPrice,
            VatRate = ti.VatRate
        }).ToList()
    };

    private static InvoiceTemplate MapToEntity(TemplateDto dto) => new()
    {
        Name = dto.Name,
        Description = dto.Description,
        WorkCarriedOut = dto.WorkCarriedOut,
        Items = dto.Items.Select(ti => new TemplateItem
        {
            ItemType = ti.ItemType,
            Description = ti.Description,
            Quantity = ti.Quantity,
            DefaultUnitPrice = ti.DefaultUnitPrice,
            VatRate = ti.VatRate
        }).ToList()
    };
}

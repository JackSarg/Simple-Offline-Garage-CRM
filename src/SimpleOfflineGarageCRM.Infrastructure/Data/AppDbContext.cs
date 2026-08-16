using SimpleOfflineGarageCRM.Domain.Entities;
using SimpleOfflineGarageCRM.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace SimpleOfflineGarageCRM.Infrastructure.Data;

/// <summary>
/// The single EF Core DbContext for the application.
/// Uses SQLite as the backing store and applies soft-delete global query filters
/// so deleted records are invisible to all normal queries.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<InvoiceTemplate> InvoiceTemplates => Set<InvoiceTemplate>();
    public DbSet<TemplateItem> TemplateItems => Set<TemplateItem>();
    public DbSet<BusinessSettings> BusinessSettings => Set<BusinessSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── Soft Delete Global Filters ────────────────────────────────────────
        // Ensures IsDeleted records are invisible unless explicitly IgnoreQueryFilters() is called.
        modelBuilder.Entity<Customer>().HasQueryFilter(c => !c.IsDeleted);
        modelBuilder.Entity<Vehicle>().HasQueryFilter(v => !v.IsDeleted);
        modelBuilder.Entity<Invoice>().HasQueryFilter(i => !i.IsDeleted);
        modelBuilder.Entity<InvoiceTemplate>().HasQueryFilter(t => !t.IsDeleted);

        // ── Unique Indexes ────────────────────────────────────────────────────
        modelBuilder.Entity<Vehicle>()
            .HasIndex(v => v.Registration)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = 0");

        modelBuilder.Entity<Invoice>()
            .HasIndex(i => i.InvoiceNumber)
            .IsUnique();

        // ── Decimal Column Types (explicit for SQLite) ────────────────────────
        modelBuilder.Entity<Invoice>(e =>
        {
            e.Property(i => i.SubTotal).HasColumnType("decimal(10,2)");
            e.Property(i => i.VatRate).HasColumnType("decimal(5,2)");
            e.Property(i => i.VatAmount).HasColumnType("decimal(10,2)");
            e.Property(i => i.TotalAmount).HasColumnType("decimal(10,2)");
        });

        modelBuilder.Entity<InvoiceItem>(e =>
        {
            e.Property(ii => ii.Quantity).HasColumnType("decimal(10,3)");
            e.Property(ii => ii.UnitPrice).HasColumnType("decimal(10,2)");
            e.Property(ii => ii.LineTotal).HasColumnType("decimal(10,2)");
            e.Property(ii => ii.VatRate).HasColumnType("decimal(5,2)");
            e.Property(ii => ii.VatAmount).HasColumnType("decimal(10,2)");
            e.Property(ii => ii.TotalAmount).HasColumnType("decimal(10,2)");
        });

        modelBuilder.Entity<TemplateItem>(e =>
        {
            e.Property(ti => ti.Quantity).HasColumnType("decimal(10,3)");
            e.Property(ti => ti.DefaultUnitPrice).HasColumnType("decimal(10,2)");
            e.Property(ti => ti.VatRate).HasColumnType("decimal(5,2)");
        });

        modelBuilder.Entity<BusinessSettings>(e =>
        {
            e.Property(s => s.DefaultVatRate).HasColumnType("decimal(5,2)");
            e.Property(s => s.DefaultMotPrice).HasColumnType("decimal(10,2)");
        });

        // ── Relationships ─────────────────────────────────────────────────────
        // Customer → Vehicles (restrict delete to prevent data loss)
        modelBuilder.Entity<Vehicle>()
            .HasOne(v => v.Customer)
            .WithMany(c => c.Vehicles)
            .HasForeignKey(v => v.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Customer → Invoices
        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.Customer)
            .WithMany(c => c.Invoices)
            .HasForeignKey(i => i.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Vehicle → Invoices
        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.Vehicle)
            .WithMany(v => v.Invoices)
            .HasForeignKey(i => i.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        // Invoice → InvoiceItems (cascade: items deleted with invoice)
        modelBuilder.Entity<InvoiceItem>()
            .HasOne(ii => ii.Invoice)
            .WithMany(i => i.Items)
            .HasForeignKey(ii => ii.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // InvoiceTemplate → TemplateItems (cascade: items deleted with template)
        modelBuilder.Entity<TemplateItem>()
            .HasOne(ti => ti.Template)
            .WithMany(t => t.Items)
            .HasForeignKey(ti => ti.TemplateId)
            .OnDelete(DeleteBehavior.Cascade);

        // ── Seed Data ─────────────────────────────────────────────────────────
        modelBuilder.Entity<BusinessSettings>().HasData(new BusinessSettings
        {
            Id = 1,
            GarageName = "",
            DefaultVatRate = 20.00m,
            DefaultMotPrice = 58.00m,
            InvoiceNumberPrefix = "INV",
            InvoiceStorageBasePath = string.Empty
        });
    }

    /// <summary>Automatically updates UpdatedAt (and CreatedAt on insert) before saving.</summary>
    public override int SaveChanges()
    {
        ApplyTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyTimestamps()
    {
        var entries = ChangeTracker.Entries<BaseEntity>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified);

        var now = DateTime.UtcNow;
        foreach (var entry in entries)
        {
            entry.Entity.UpdatedAt = now;
            if (entry.State == EntityState.Added)
                entry.Entity.CreatedAt = now;
        }
    }
}

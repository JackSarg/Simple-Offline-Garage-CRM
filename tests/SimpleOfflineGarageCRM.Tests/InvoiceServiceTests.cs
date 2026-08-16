using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Domain.Entities;
using SimpleOfflineGarageCRM.Domain.Enums;
using SimpleOfflineGarageCRM.Infrastructure.Data;
using SimpleOfflineGarageCRM.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace SimpleOfflineGarageCRM.Tests;

public class InvoiceServiceTests
{
    [Fact]
    public async Task AddAsync_WithMotLine_UpdatesVehicleExpiryFromInvoiceDate()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var factory = new TestDbContextFactory(options);

        await using (var db = await factory.CreateDbContextAsync())
        {
            var customer = new Customer { FirstName = "Jane", LastName = "Smith" };
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
            db.Vehicles.Add(new Vehicle
            {
                Id = 7,
                CustomerId = customer.Id,
                Registration = "AB12 CDE",
                Make = "Ford",
                Model = "Focus"
            });
            await db.SaveChangesAsync();
        }

        var service = new InvoiceService(factory);
        await service.AddAsync(new InvoiceDto
        {
            InvoiceNumber = "INV-MOT-1",
            CustomerId = 1,
            VehicleId = 7,
            Date = new DateTime(2026, 7, 11),
            MileageAtService = 48620,
            Items =
            [
                new InvoiceItemDto
                {
                    ItemType = InvoiceItemType.MOT,
                    Description = "MOT test",
                    Quantity = 1m,
                    UnitPrice = 58m,
                    VatRate = 0m
                }
            ]
        });

        await using var verificationDb = await factory.CreateDbContextAsync();
        var vehicle = await verificationDb.Vehicles.SingleAsync(v => v.Id == 7);
        Assert.Equal(new DateTime(2027, 7, 11), vehicle.MotExpiryDate);
        Assert.Equal(48620, vehicle.CurrentMileage);
    }

    [Fact]
    public async Task UpdateAsync_WhenMotLineIsAdded_UpdatesVehicleExpiry()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var factory = new TestDbContextFactory(options);

        int invoiceId;
        await using (var db = await factory.CreateDbContextAsync())
        {
            var customer = new Customer { FirstName = "Jane", LastName = "Smith" };
            var vehicle = new Vehicle { Registration = "CD34 EFG", Make = "Ford", Model = "Focus", Customer = customer };
            var invoice = new Invoice
            {
                InvoiceNumber = "INV-EDIT-MOT",
                Customer = customer,
                Vehicle = vehicle,
                Date = new DateTime(2026, 7, 1),
                Items = [new InvoiceItem { ItemType = InvoiceItemType.Labour, Description = "Inspection", Quantity = 1, UnitPrice = 20 }]
            };
            db.Invoices.Add(invoice);
            await db.SaveChangesAsync();
            invoiceId = invoice.Id;
        }

        var service = new InvoiceService(factory);
        var dto = await service.GetByIdAsync(invoiceId);
        Assert.NotNull(dto);
        dto!.Date = new DateTime(2026, 8, 20);
        dto.Items.Add(new InvoiceItemDto
        {
            ItemType = InvoiceItemType.MOT,
            Description = "MOT test",
            Quantity = 1,
            UnitPrice = 58,
            VatRate = 0
        });

        await service.UpdateAsync(dto);

        await using var verificationDb = await factory.CreateDbContextAsync();
        var updatedVehicle = await verificationDb.Vehicles.SingleAsync();
        Assert.Equal(new DateTime(2027, 8, 20), updatedVehicle.MotExpiryDate);
    }

    [Fact]
    public async Task AddAsync_WithNoLines_IsRejected()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var service = new InvoiceService(new TestDbContextFactory(options));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AddAsync(new InvoiceDto { InvoiceNumber = "INV-EMPTY" }));

        Assert.Equal("An invoice must contain at least one line item.", exception.Message);
        await using var verificationDb = new AppDbContext(options);
        Assert.Empty(await verificationDb.Invoices.ToListAsync());
    }

    [Fact]
    public async Task UpdateAsync_WithNoLines_IsRejectedWithoutDeletingExistingLines()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var factory = new TestDbContextFactory(options);

        int invoiceId;
        await using (var db = await factory.CreateDbContextAsync())
        {
            var customer = new Customer { FirstName = "Jane", LastName = "Smith" };
            var vehicle = new Vehicle { Registration = "EF56 HIJ", Customer = customer };
            var invoice = new Invoice
            {
                InvoiceNumber = "INV-PRESERVE",
                Customer = customer,
                Vehicle = vehicle,
                Items =
                [
                    new InvoiceItem
                    {
                        Description = "Service",
                        Quantity = 1m,
                        UnitPrice = 100m,
                        LineTotal = 100m,
                        VatRate = 20m,
                        VatAmount = 20m,
                        TotalAmount = 120m
                    }
                ]
            };
            db.Invoices.Add(invoice);
            await db.SaveChangesAsync();
            invoiceId = invoice.Id;
        }

        var service = new InvoiceService(factory);
        var dto = await service.GetByIdAsync(invoiceId);
        Assert.NotNull(dto);
        dto!.Items.Clear();

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(dto));

        await using var verificationDb = await factory.CreateDbContextAsync();
        var unchanged = await verificationDb.Invoices.Include(i => i.Items).SingleAsync(i => i.Id == invoiceId);
        var item = Assert.Single(unchanged.Items);
        Assert.Equal("Service", item.Description);
        Assert.Equal(120m, item.TotalAmount);
    }

    private sealed class TestDbContextFactory(DbContextOptions<AppDbContext> options)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);

        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateDbContext());
    }
}

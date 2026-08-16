using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Services;
using Xunit;

namespace SimpleOfflineGarageCRM.Tests;

public class InvoiceCalculatorTests
{
    [Fact]
    public void Calculate_SupportsMixedVatRates()
    {
        var items = new[]
        {
            Item(3m, 33.33m, 20m),
            Item(1m, 25m, 0m),
            Item(1m, 10m, 5m)
        };

        var totals = InvoiceCalculator.Calculate(items);

        Assert.Equal(134.99m, totals.NetAmount);
        Assert.Equal(20.50m, totals.VatAmount);
        Assert.Equal(155.49m, totals.GrossAmount);
    }

    [Fact]
    public void Calculate_RoundsVatPerLine()
    {
        var items = new[] { Item(1m, 0.03m, 20m), Item(1m, 0.03m, 20m) };

        var totals = InvoiceCalculator.Calculate(items);

        Assert.Equal(0.02m, totals.VatAmount);
        Assert.Equal(0.08m, totals.GrossAmount);
    }

    [Fact]
    public void Recalculate_PopulatesLineNetVatAndGross()
    {
        var item = Item(2.5m, 12m, 5m);

        InvoiceCalculator.Recalculate(item);

        Assert.Equal(30m, item.LineTotal);
        Assert.Equal(1.50m, item.VatAmount);
        Assert.Equal(31.50m, item.TotalAmount);
    }

    private static InvoiceItemDto Item(decimal quantity, decimal price, decimal vatRate) => new()
    {
        Quantity = quantity,
        UnitPrice = price,
        VatRate = vatRate
    };
}

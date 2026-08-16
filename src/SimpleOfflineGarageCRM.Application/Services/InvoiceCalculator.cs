using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Services;

/// <summary>
/// Central invoice arithmetic. Unit prices are VAT-exclusive and VAT is rounded
/// independently on each line, which matches how the saved invoice is presented.
/// </summary>
public static class InvoiceCalculator
{
    public static InvoiceTotals Calculate(IEnumerable<InvoiceItemDto> items)
    {
        decimal net = 0m;
        decimal vat = 0m;

        foreach (var item in items)
        {
            var lineNet = Math.Round(item.Quantity * item.UnitPrice, 2, MidpointRounding.AwayFromZero);
            var lineVat = Math.Round(lineNet * item.VatRate / 100m, 2, MidpointRounding.AwayFromZero);
            net += lineNet;
            vat += lineVat;
        }

        return new InvoiceTotals(net, vat, net + vat);
    }

    public static void Recalculate(InvoiceItemDto item)
    {
        item.LineTotal = Math.Round(item.Quantity * item.UnitPrice, 2, MidpointRounding.AwayFromZero);
        item.VatAmount = Math.Round(item.LineTotal * item.VatRate / 100m, 2, MidpointRounding.AwayFromZero);
        item.TotalAmount = item.LineTotal + item.VatAmount;
    }
}

public readonly record struct InvoiceTotals(decimal NetAmount, decimal VatAmount, decimal GrossAmount);

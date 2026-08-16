using CommunityToolkit.Mvvm.ComponentModel;
using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// Represents a single editable line item within the invoice builder.
/// When Quantity or UnitPrice changes, LineTotal is recalculated and
/// the Changed event is fired so the parent VM can update running totals.
/// </summary>
public partial class InvoiceLineItemViewModel : ObservableObject
{
    /// <summary>0 = new item (not yet persisted); >0 = existing InvoiceItem.Id</summary>
    public int ExistingId { get; set; }
    public decimal MotDefaultPrice { get; set; } = 58m;

    [ObservableProperty]
    private InvoiceItemType _itemType = InvoiceItemType.Labour;

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private decimal _quantity = 1m;

    [ObservableProperty]
    private decimal _unitPrice;

    [ObservableProperty]
    private decimal _lineTotal;

    [ObservableProperty]
    private decimal _vatRate = 20m;

    [ObservableProperty]
    private decimal _vatAmount;

    [ObservableProperty]
    private decimal _totalAmount;

    /// <summary>Raised whenever Quantity or UnitPrice changes so the parent can recalculate totals.</summary>
    public event Action? Changed;

    partial void OnItemTypeChanged(InvoiceItemType value)
    {
        if (value != InvoiceItemType.MOT) return;
        if (string.IsNullOrWhiteSpace(Description))
            Description = "MOT test";
        UnitPrice = MotDefaultPrice;
        VatRate = 0m;
    }

    partial void OnQuantityChanged(decimal value)
    {
        Recalculate();
    }

    partial void OnUnitPriceChanged(decimal value)
    {
        Recalculate();
    }

    partial void OnVatRateChanged(decimal value)
    {
        Recalculate();
    }

    private void Recalculate()
    {
        LineTotal = Math.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);
        VatAmount = Math.Round(LineTotal * VatRate / 100m, 2, MidpointRounding.AwayFromZero);
        TotalAmount = LineTotal + VatAmount;
        Changed?.Invoke();
    }
}

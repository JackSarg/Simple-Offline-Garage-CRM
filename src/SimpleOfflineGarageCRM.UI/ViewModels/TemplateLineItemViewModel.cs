using CommunityToolkit.Mvvm.ComponentModel;
using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// Represents a single editable line item within the template builder.
/// </summary>
public partial class TemplateLineItemViewModel : ObservableObject
{
    public int ExistingId { get; set; }
    public decimal MotDefaultPrice { get; set; } = 58m;

    [ObservableProperty]
    private InvoiceItemType _itemType = InvoiceItemType.Labour;

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private decimal _quantity = 1m;

    [ObservableProperty]
    private decimal _defaultUnitPrice;

    [ObservableProperty]
    private decimal _vatRate = 20m;

    public decimal LineTotal => Quantity * DefaultUnitPrice;
    public decimal VatAmount => LineTotal * VatRate / 100m;
    public decimal TotalAmount => LineTotal + VatAmount;

    partial void OnQuantityChanged(decimal value) => NotifyTotalsChanged();
    partial void OnDefaultUnitPriceChanged(decimal value) => NotifyTotalsChanged();
    partial void OnVatRateChanged(decimal value) => NotifyTotalsChanged();

    partial void OnItemTypeChanged(InvoiceItemType value)
    {
        if (value != InvoiceItemType.MOT) return;
        if (string.IsNullOrWhiteSpace(Description)) Description = "MOT test";
        DefaultUnitPrice = MotDefaultPrice;
        VatRate = 0m;
    }

    private void NotifyTotalsChanged()
    {
        OnPropertyChanged(nameof(LineTotal));
        OnPropertyChanged(nameof(VatAmount));
        OnPropertyChanged(nameof(TotalAmount));
    }
}

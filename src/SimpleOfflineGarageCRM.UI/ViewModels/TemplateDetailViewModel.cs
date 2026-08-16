using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Domain.Enums;
using MaterialDesignThemes.Wpf;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// ViewModel for the Add / Edit Template dialog.
/// Newed up directly (no service deps) — TemplateDetailViewModel is not registered in DI.
/// </summary>
public partial class TemplateDetailViewModel : ObservableValidator
{
    private readonly ISettingsService _settingsService;
    private int _existingId;
    private decimal _defaultMotPrice = 58m;

    public IReadOnlyList<InvoiceItemType> ItemTypes { get; } = Enum.GetValues<InvoiceItemType>();
    public IReadOnlyList<decimal> VatRates { get; } = new decimal[] { 0m, 5m, 20m };

    [ObservableProperty]
    [Required(ErrorMessage = "Template name is required")]
    [MaxLength(100, ErrorMessage = "Maximum 100 characters")]
    private string _name = string.Empty;

    [ObservableProperty]
    private string? _description;

    [ObservableProperty]
    private string? _workCarriedOut;

    [ObservableProperty]
    private string _title = "New Template";

    [ObservableProperty]
    private string? _validationMessage;

    public ObservableCollection<TemplateLineItemViewModel> Items { get; } = new();

    public decimal SubTotal => Items.Sum(i => i.LineTotal);
    public decimal VatAmount => Items.Sum(i => i.VatAmount);
    public decimal TotalAmount => Items.Sum(i => i.TotalAmount);

    public TemplateDetailViewModel(ISettingsService settingsService)
    {
        _settingsService = settingsService;
        Items.CollectionChanged += OnItemsChanged;
    }

    // ── Initialisation ────────────────────────────────────────────────────────

    public async Task InitialiseAsync(TemplateDto? template)
    {
        _defaultMotPrice = (await _settingsService.GetSettingsAsync()).DefaultMotPrice;

        if (template is null)
        {
            Title = "New Template";
            _existingId = 0;
            Items.Clear();
            return;
        }

        Title = $"Edit Template — {template.Name}";
        _existingId = template.Id;
        Name = template.Name;
        Description = template.Description;
        WorkCarriedOut = template.WorkCarriedOut;
        Items.Clear();
        foreach (var item in template.Items)
        {
            Items.Add(new TemplateLineItemViewModel
            {
                MotDefaultPrice = _defaultMotPrice,
                ExistingId = item.Id,
                ItemType = item.ItemType,
                Description = item.Description,
                Quantity = item.Quantity,
                DefaultUnitPrice = item.DefaultUnitPrice,
                VatRate = item.VatRate
            });
        }
    }

    public TemplateDto ToDto() => new()
    {
        Id = _existingId,
        Name = Name.Trim(),
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
        WorkCarriedOut = string.IsNullOrWhiteSpace(WorkCarriedOut) ? null : WorkCarriedOut.Trim(),
        Items = Items.Select(i => new TemplateItemDto
        {
            Id = i.ExistingId,
            ItemType = i.ItemType,
            Description = i.Description,
            Quantity = i.Quantity,
            DefaultUnitPrice = i.DefaultUnitPrice,
            VatRate = i.VatRate
        }).ToList()
    };

    // ── Commands ──────────────────────────────────────────────────────────────

    [RelayCommand]
    private void AddItem() => Items.Add(new TemplateLineItemViewModel { MotDefaultPrice = _defaultMotPrice });

    [RelayCommand]
    private void RemoveItem(TemplateLineItemViewModel item) => Items.Remove(item);

    [RelayCommand]
    private void Save()
    {
        ValidateAllProperties();
        if (HasErrors) return;

        if (!Items.Any())
        {
            ValidationMessage = "Please add at least one item before saving.";
            return;
        }

        if (Items.Any(i => string.IsNullOrWhiteSpace(i.Description)
                        || i.Quantity <= 0m
                        || i.DefaultUnitPrice < 0m
                        || i.VatRate is < 0m or > 100m))
        {
            ValidationMessage = "Check each item: add a description, use a quantity above zero, a non-negative price, and VAT from 0% to 100%.";
            return;
        }

        ValidationMessage = null;
        DialogHost.Close("RootDialog", true);
    }

    [RelayCommand]
    private void Cancel() => DialogHost.Close("RootDialog", false);

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
            foreach (TemplateLineItemViewModel item in e.OldItems)
                item.PropertyChanged -= OnItemPropertyChanged;
        if (e.NewItems is not null)
            foreach (TemplateLineItemViewModel item in e.NewItems)
                item.PropertyChanged += OnItemPropertyChanged;
        NotifyTotalsChanged();
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e) => NotifyTotalsChanged();

    private void NotifyTotalsChanged()
    {
        OnPropertyChanged(nameof(SubTotal));
        OnPropertyChanged(nameof(VatAmount));
        OnPropertyChanged(nameof(TotalAmount));
    }
}

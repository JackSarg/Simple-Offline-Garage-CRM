using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Domain.Enums;
using MaterialDesignThemes.Wpf;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// ViewModel for the Add / Edit Invoice dialog.
/// Resolved from DI (not newed up) because it has multiple service dependencies.
/// </summary>
public partial class InvoiceBuilderViewModel : ObservableValidator
{
    private readonly IInvoiceService _invoiceService;
    private readonly ICustomerService _customerService;
    private readonly IVehicleService _vehicleService;
    private readonly ITemplateService _templateService;
    private readonly ISettingsService _settingsService;

    private int _existingId;
    private string _existingInvoiceNumber = string.Empty;
    private bool _isInitialising;
    private bool _isSynchronisingSelection;
    private decimal _defaultMotPrice = 58m;
    private readonly List<VehicleDto> _allVehicles = new();
    private int _numericValidationErrorCount;

    // ── Lookup lists ──────────────────────────────────────────────────────────

    public ObservableCollection<CustomerDto> Customers { get; } = new();
    public ICollectionView CustomerView { get; }
    public ObservableCollection<VehicleDto> Vehicles { get; } = new();
    public ObservableCollection<TemplateDto> Templates { get; } = new();

    public IReadOnlyList<PaymentStatus> PaymentStatuses { get; } = Enum.GetValues<PaymentStatus>();

    public IReadOnlyList<PaymentMethod?> PaymentMethods { get; } =
        new PaymentMethod?[] { null }.Concat(Enum.GetValues<PaymentMethod>().Cast<PaymentMethod?>()).ToArray();

    public IReadOnlyList<InvoiceItemType> ItemTypes { get; } = Enum.GetValues<InvoiceItemType>();
    public IReadOnlyList<decimal> VatRates { get; } = new decimal[] { 0m, 5m, 20m };

    // ── Form fields ───────────────────────────────────────────────────────────

    [ObservableProperty]
    [Required(ErrorMessage = "Please select a customer")]
    private CustomerDto? _selectedCustomer;

    [ObservableProperty]
    private string _customerSearchText = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Please select a vehicle")]
    private VehicleDto? _selectedVehicle;

    [ObservableProperty]
    private DateTime _date = DateTime.Today;

    [ObservableProperty]
    private string? _mileageText;

    [ObservableProperty]
    private string? _workCarriedOut;

    [ObservableProperty]
    private string? _notes;

    [ObservableProperty]
    private string? _internalNotes;

    [ObservableProperty]
    private decimal _defaultVatRate = 20m;

    [ObservableProperty]
    private PaymentStatus _paymentStatus = PaymentStatus.Unpaid;

    [ObservableProperty]
    private PaymentMethod? _selectedPaymentMethod;

    [ObservableProperty]
    private TemplateDto? _selectedTemplate;

    // ── Totals (read-only, computed) ──────────────────────────────────────────

    [ObservableProperty]
    private decimal _subTotal;

    [ObservableProperty]
    private decimal _vatAmount;

    [ObservableProperty]
    private decimal _totalAmount;

    // ── State ─────────────────────────────────────────────────────────────────

    [ObservableProperty]
    private string _title = "New Invoice";

    [ObservableProperty]
    private string _garageName = "Garage CRM";

    [ObservableProperty]
    private string _invoiceNumberDisplay = string.Empty;

    [ObservableProperty]
    private string? _validationMessage;

    // ── Line items ────────────────────────────────────────────────────────────

    public ObservableCollection<InvoiceLineItemViewModel> Items { get; } = new();

    // ── Constructor ───────────────────────────────────────────────────────────

    public InvoiceBuilderViewModel(
        IInvoiceService invoiceService,
        ICustomerService customerService,
        IVehicleService vehicleService,
        ITemplateService templateService,
        ISettingsService settingsService)
    {
        _invoiceService = invoiceService;
        _customerService = customerService;
        _vehicleService = vehicleService;
        _templateService = templateService;
        _settingsService = settingsService;
        CustomerView = CollectionViewSource.GetDefaultView(Customers);
        CustomerView.Filter = FilterCustomer;

        Items.CollectionChanged += (_, _) => RecalculateTotals();
    }

    // ── Property change hooks ─────────────────────────────────────────────────

    partial void OnSelectedCustomerChanged(CustomerDto? value)
    {
        if (_isInitialising) return;

        var selectedVehicle = SelectedVehicle;
        RefreshVehicleList(value?.Id);
        if (selectedVehicle is not null && selectedVehicle.CustomerId != value?.Id)
            SelectedVehicle = null;

        if (value is not null && !string.Equals(CustomerSearchText, value.FullName, StringComparison.Ordinal))
            CustomerSearchText = value.FullName;
    }

    partial void OnCustomerSearchTextChanged(string value) => CustomerView.Refresh();

    private bool FilterCustomer(object item)
    {
        if (item is not CustomerDto customer || string.IsNullOrWhiteSpace(CustomerSearchText)) return true;
        var tokens = CustomerSearchText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return tokens.All(token => customer.FullName.Contains(token, StringComparison.OrdinalIgnoreCase));
    }

    partial void OnSelectedVehicleChanged(VehicleDto? value)
    {
        if (_isInitialising || _isSynchronisingSelection || value is null) return;

        _isSynchronisingSelection = true;
        try
        {
            SelectedCustomer = Customers.FirstOrDefault(c => c.Id == value.CustomerId);
        }
        finally
        {
            _isSynchronisingSelection = false;
        }

        MileageText = value.CurrentMileage is > 0 ? value.CurrentMileage.Value.ToString() : null;
    }

    // ── Initialisation ────────────────────────────────────────────────────────

    /// <summary>
    /// Load lookup data and optionally populate the form for editing an existing invoice.
    /// Must be awaited before showing the dialog.
    /// </summary>
    public async Task InitialiseAsync(InvoiceDto? invoice = null)
    {
        _isInitialising = true;
        try
        {
            var settings = await _settingsService.GetSettingsAsync();
            GarageName = settings.GarageName;
            _defaultMotPrice = settings.DefaultMotPrice;

            var customers = await _customerService.GetAllAsync();
            Customers.Clear();
            foreach (var c in customers) Customers.Add(c);

            var vehicles = await _vehicleService.GetAllAsync();
            _allVehicles.Clear();
            _allVehicles.AddRange(vehicles.OrderBy(v => v.Registration));
            RefreshVehicleList(null);

            var templates = await _templateService.GetAllAsync();
            Templates.Clear();
            foreach (var t in templates) Templates.Add(t);

            if (invoice is null)
            {
                Title = "New Invoice";
                _existingId = 0;
                _existingInvoiceNumber = await _invoiceService.GenerateNextInvoiceNumberAsync();
                InvoiceNumberDisplay = _existingInvoiceNumber;
                DefaultVatRate = settings.DefaultVatRate;
                Items.Clear();
                Items.Add(CreateLineItem());
                return;
            }

            // Edit mode
            Title = $"Edit Invoice — {invoice.InvoiceNumber}";
            _existingId = invoice.Id;
            _existingInvoiceNumber = invoice.InvoiceNumber;
            InvoiceNumberDisplay = invoice.InvoiceNumber;
            SelectedCustomer = Customers.FirstOrDefault(c => c.Id == invoice.CustomerId);
            Date = invoice.Date;
            MileageText = invoice.MileageAtService?.ToString();
            WorkCarriedOut = invoice.WorkCarriedOut;
            Notes = invoice.Notes;
            InternalNotes = invoice.InternalNotes;
            DefaultVatRate = invoice.VatRate;
            PaymentStatus = invoice.PaymentStatus;
            SelectedPaymentMethod = invoice.PaymentMethod;
        }
        finally
        {
            _isInitialising = false;
        }

        if (invoice is not null)
        {
            _isInitialising = true;
            try
            {
                SelectedVehicle = Vehicles.FirstOrDefault(v => v.Id == invoice.VehicleId);
            }
            finally
            {
                _isInitialising = false;
            }
            RefreshVehicleList(SelectedCustomer?.Id);
            CustomerSearchText = SelectedCustomer?.FullName ?? string.Empty;
        }

        // Restore line items
        if (invoice is not null)
        {
            Items.Clear();
            foreach (var item in invoice.Items)
            {
                var vm = CreateLineItem();
                vm.ExistingId = item.Id;
                vm.ItemType = item.ItemType;
                vm.Description = item.Description;
                vm.Quantity = item.Quantity;
                vm.UnitPrice = item.UnitPrice;
                vm.VatRate = item.VatRate;
                Items.Add(vm);
            }
            RecalculateTotals();
        }
    }

    private async Task LoadVehiclesAsync(int customerId)
    {
        var vehicles = await _vehicleService.GetByCustomerAsync(customerId);
        Vehicles.Clear();
        foreach (var v in vehicles) Vehicles.Add(v);
    }

    // ── Template loading ──────────────────────────────────────────────────────

    [RelayCommand]
    private void ApplyTemplate()
    {
        if (SelectedTemplate is null) return;

        // A template defines the complete line-item set for this invoice.
        Items.Clear();
        WorkCarriedOut = SelectedTemplate.WorkCarriedOut;
        foreach (var item in SelectedTemplate.Items)
        {
            var vm = CreateLineItem();
            vm.ItemType = item.ItemType;
            vm.Description = item.Description;
            vm.Quantity = item.Quantity;
            vm.UnitPrice = item.DefaultUnitPrice;
            vm.VatRate = item.VatRate;
            Items.Add(vm);
        }
        RecalculateTotals();
        SelectedTemplate = null;
    }

    // ── Item management ───────────────────────────────────────────────────────

    [RelayCommand]
    private void AddItem() => Items.Add(CreateLineItem());

    [RelayCommand]
    private void ApplyDefaultVatToAll()
    {
        foreach (var item in Items)
            item.VatRate = DefaultVatRate;
        RecalculateTotals();
    }

    public async Task InitialiseForNewAsync(int customerId, int vehicleId)
    {
        await InitialiseAsync();
        _isInitialising = true;
        try
        {
            SelectedCustomer = Customers.FirstOrDefault(c => c.Id == customerId);
            if (SelectedCustomer is null) return;
            SelectedVehicle = Vehicles.FirstOrDefault(v => v.Id == vehicleId);
            MileageText = SelectedVehicle?.CurrentMileage is > 0
                ? SelectedVehicle.CurrentMileage.Value.ToString()
                : null;
        }
        finally
        {
            _isInitialising = false;
        }
        RefreshVehicleList(SelectedCustomer?.Id);
        CustomerSearchText = SelectedCustomer?.FullName ?? string.Empty;
    }

    private void RefreshVehicleList(int? customerId)
    {
        var selectedId = SelectedVehicle?.Id;
        Vehicles.Clear();
        foreach (var vehicle in _allVehicles.Where(v => !customerId.HasValue || v.CustomerId == customerId.Value))
            Vehicles.Add(vehicle);
        if (selectedId.HasValue)
            SelectedVehicle = Vehicles.FirstOrDefault(v => v.Id == selectedId.Value);
    }

    [RelayCommand]
    private void RemoveItem(InvoiceLineItemViewModel item)
    {
        item.Changed -= RecalculateTotals;
        Items.Remove(item);
        RecalculateTotals();
    }

    private InvoiceLineItemViewModel CreateLineItem()
    {
        var vm = new InvoiceLineItemViewModel { MotDefaultPrice = _defaultMotPrice };
        vm.VatRate = DefaultVatRate;
        vm.Changed += RecalculateTotals;
        return vm;
    }

    // ── Totals ────────────────────────────────────────────────────────────────

    private void RecalculateTotals()
    {
        SubTotal = Items.Sum(i => i.LineTotal);
        VatAmount = Items.Sum(i => i.VatAmount);
        TotalAmount = Items.Sum(i => i.TotalAmount);
    }

    public void SetNumericValidationError(bool hasError)
    {
        _numericValidationErrorCount = Math.Max(0, _numericValidationErrorCount + (hasError ? 1 : -1));
        if (_numericValidationErrorCount > 0)
            ValidationMessage = "Enter valid numbers for quantity, unit price and VAT.";
        else if (ValidationMessage == "Enter valid numbers for quantity, unit price and VAT.")
            ValidationMessage = null;
    }

    // ── Output ────────────────────────────────────────────────────────────────

    public InvoiceDto ToDto() => new()
    {
        Id = _existingId,
        InvoiceNumber = _existingInvoiceNumber,
        CustomerId = SelectedCustomer!.Id,
        CustomerName = SelectedCustomer.FullName,
        CustomerFirstName = SelectedCustomer.FirstName,
        CustomerLastName = SelectedCustomer.LastName,
        CustomerAddress = string.Join(", ",
            new[] { SelectedCustomer.Address, SelectedCustomer.Postcode }
                .Where(p => !string.IsNullOrWhiteSpace(p))),
        CustomerPhone = SelectedCustomer.PhoneNumber ?? string.Empty,
        CustomerEmail = SelectedCustomer.Email ?? string.Empty,
        VehicleId = SelectedVehicle!.Id,
        Registration = SelectedVehicle.Registration,
        VehicleDescription = SelectedVehicle.DisplayName,
        Date = Date,
        MileageAtService = int.TryParse(MileageText, out var m) ? m : null,
        WorkCarriedOut = string.IsNullOrWhiteSpace(WorkCarriedOut) ? null : WorkCarriedOut.Trim(),
        Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
        InternalNotes = string.IsNullOrWhiteSpace(InternalNotes) ? null : InternalNotes.Trim(),
        SubTotal = SubTotal,
        VatRate = DefaultVatRate,
        VatAmount = VatAmount,
        TotalAmount = TotalAmount,
        PaymentStatus = PaymentStatus,
        PaymentMethod = SelectedPaymentMethod,
        Items = Items.Select(i => new InvoiceItemDto
        {
            Id = i.ExistingId,
            ItemType = i.ItemType,
            Description = i.Description,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            LineTotal = i.LineTotal,
            VatRate = i.VatRate,
            VatAmount = i.VatAmount,
            TotalAmount = i.TotalAmount
        }).ToList()
    };

    // ── Commands ──────────────────────────────────────────────────────────────

    [RelayCommand]
    private void Save()
    {
        ValidateAllProperties();
        if (HasErrors) return;

        if (!Items.Any())
        {
            ValidationMessage = "Please add at least one line item before saving.";
            return;
        }

        if (Items.Any(i => string.IsNullOrWhiteSpace(i.Description)))
        {
            ValidationMessage = "Every line item needs a description.";
            return;
        }

        if (Items.Any(i => i.Quantity <= 0m || i.UnitPrice < 0m || i.VatRate is < 0m or > 100m))
        {
            ValidationMessage = "Check each line: quantity must be above zero, price cannot be negative, and VAT must be between 0% and 100%.";
            return;
        }

        ValidationMessage = null;
        DialogHost.Close("RootDialog", true);
    }

    [RelayCommand]
    private void Cancel() => DialogHost.Close("RootDialog", false);
}

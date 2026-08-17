using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using SimpleOfflineGarageCRM.UI.ViewModels;

namespace SimpleOfflineGarageCRM.UI.Views;

public partial class InvoiceBuilderView : UserControl
{
    public InvoiceBuilderView()
    {
        InitializeComponent();
        DataContextChanged += InvoiceBuilderView_DataContextChanged;
    }

    private void InvoiceBuilderView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is InvoiceBuilderViewModel oldViewModel)
            oldViewModel.Items.CollectionChanged -= InvoiceItems_CollectionChanged;

        if (e.NewValue is InvoiceBuilderViewModel newViewModel)
            newViewModel.Items.CollectionChanged += InvoiceItems_CollectionChanged;
    }

    private void InvoiceItems_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action != NotifyCollectionChangedAction.Add)
            return;

        Dispatcher.BeginInvoke(
            LineItemsScrollViewer.ScrollToEnd,
            DispatcherPriority.Loaded);
    }

    private void VehicleComboBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is ComboBox { HasItems: true } comboBox)
            comboBox.IsDropDownOpen = true;
    }

    private void CustomerComboBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is ComboBox comboBox)
            comboBox.IsDropDownOpen = true;
    }

    private void UnitPriceTextBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is TextBox textBox)
            textBox.SelectAll();
    }

    private void UnitPriceTextBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not TextBox { IsKeyboardFocusWithin: false } textBox) return;

        e.Handled = true;
        textBox.Focus();
    }

    private void NumericField_ValidationError(object sender, ValidationErrorEventArgs e)
    {
        if (DataContext is InvoiceBuilderViewModel viewModel)
            viewModel.SetNumericValidationError(e.Action == ValidationErrorEventAction.Added);
    }
}

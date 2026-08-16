using System.Windows.Controls;
using System.Windows.Input;
using SimpleOfflineGarageCRM.UI.ViewModels;

namespace SimpleOfflineGarageCRM.UI.Views;

public partial class InvoiceBuilderView : UserControl
{
    public InvoiceBuilderView()
    {
        InitializeComponent();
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

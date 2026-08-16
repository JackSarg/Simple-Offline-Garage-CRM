using System.Windows.Controls;
using System.Windows.Input;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.UI.ViewModels;

namespace SimpleOfflineGarageCRM.UI.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
    }

    private void InvoiceGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is DataGrid { SelectedItem: InvoiceDto invoice }
            && DataContext is DashboardViewModel vm)
            _ = vm.OpenInvoiceCommand.ExecuteAsync(invoice);
    }

    private void CustomerFilterComboBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is ComboBox comboBox)
            comboBox.IsDropDownOpen = true;
    }
}

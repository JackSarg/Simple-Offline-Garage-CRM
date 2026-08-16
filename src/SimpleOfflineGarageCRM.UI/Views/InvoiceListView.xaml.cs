using System.Windows.Controls;
using System.Windows.Input;
using SimpleOfflineGarageCRM.UI.ViewModels;

namespace SimpleOfflineGarageCRM.UI.Views;

public partial class InvoiceListView : UserControl
{
    public InvoiceListView()
    {
        InitializeComponent();
    }

    private void UserControl_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is InvoiceListViewModel vm)
            vm.Initialise();
    }

    private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is InvoiceListViewModel vm && vm.SelectedInvoice is not null)
            _ = vm.EditInvoiceCommand.ExecuteAsync(null);
    }
}

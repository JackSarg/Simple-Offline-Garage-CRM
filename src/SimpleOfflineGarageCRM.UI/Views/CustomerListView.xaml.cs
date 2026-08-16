using System.Windows.Controls;
using System.Windows.Input;
using SimpleOfflineGarageCRM.UI.ViewModels;

namespace SimpleOfflineGarageCRM.UI.Views;

public partial class CustomerListView : UserControl
{
    public CustomerListView()
    {
        InitializeComponent();
    }

    private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is CustomerListViewModel vm && vm.SelectedCustomer is not null)
            _ = vm.EditCustomerCommand.ExecuteAsync(null);
    }
}


using System.Windows.Controls;
using System.Windows.Input;
using SimpleOfflineGarageCRM.UI.ViewModels;

namespace SimpleOfflineGarageCRM.UI.Views;

public partial class VehicleListView : UserControl
{
    public VehicleListView()
    {
        InitializeComponent();
    }

    private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is VehicleListViewModel vm && vm.SelectedVehicle is not null)
            _ = vm.EditVehicleCommand.ExecuteAsync(null);
    }
}


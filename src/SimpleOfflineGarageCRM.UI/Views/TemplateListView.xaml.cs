using System.Windows.Controls;
using System.Windows.Input;
using SimpleOfflineGarageCRM.UI.ViewModels;

namespace SimpleOfflineGarageCRM.UI.Views;

public partial class TemplateListView : UserControl
{
    public TemplateListView()
    {
        InitializeComponent();
    }

    private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is TemplateListViewModel vm && vm.SelectedTemplate is not null)
            _ = vm.EditTemplateCommand.ExecuteAsync(null);
    }
}

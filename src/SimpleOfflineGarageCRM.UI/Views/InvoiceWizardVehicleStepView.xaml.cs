using System.Windows.Controls;
using System.Windows.Input;

namespace SimpleOfflineGarageCRM.UI.Views;

public partial class InvoiceWizardVehicleStepView : UserControl
{
    public InvoiceWizardVehicleStepView() => InitializeComponent();

    private void VehicleComboBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is ComboBox { HasItems: true } comboBox)
            comboBox.IsDropDownOpen = true;
    }
}

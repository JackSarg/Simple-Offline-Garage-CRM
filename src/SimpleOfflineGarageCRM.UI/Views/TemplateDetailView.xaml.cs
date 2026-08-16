using System.Windows.Controls;
using System.Windows.Input;

namespace SimpleOfflineGarageCRM.UI.Views;

public partial class TemplateDetailView : UserControl
{
    public TemplateDetailView()
    {
        InitializeComponent();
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
}

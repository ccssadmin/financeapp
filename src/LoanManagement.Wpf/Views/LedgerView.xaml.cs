using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Windows.Input;

namespace LoanManagement.Wpf.Views;

public partial class LedgerView : UserControl
{
    private static readonly Regex TwoDecimalRegex = new(@"^\d*(\.\d{0,2})?$", RegexOptions.Compiled);

    public LedgerView()
    {
        InitializeComponent();
    }

    private void DecimalBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (sender is not TextBox tb)
        {
            return;
        }

        var nextText = tb.Text.Remove(tb.SelectionStart, tb.SelectionLength).Insert(tb.SelectionStart, e.Text);
        e.Handled = !TwoDecimalRegex.IsMatch(nextText);
    }
}

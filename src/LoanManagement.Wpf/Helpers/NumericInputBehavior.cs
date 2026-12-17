using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LoanManagement.Wpf.Helpers;

public enum InputMode
{
    None,
    Integer,
    Decimal2,
    Decimal4
}

public static partial class NumericInputBehavior
{
    public static readonly DependencyProperty ModeProperty =
        DependencyProperty.RegisterAttached(
            "Mode",
            typeof(InputMode),
            typeof(NumericInputBehavior),
            new PropertyMetadata(InputMode.None, OnModeChanged));

    public static InputMode GetMode(DependencyObject obj) => (InputMode)obj.GetValue(ModeProperty);
    public static void SetMode(DependencyObject obj, InputMode value) => obj.SetValue(ModeProperty, value);

    [GeneratedRegex(@"^\d*$")]
    private static partial Regex IntegerRegex();

    [GeneratedRegex(@"^\d*(\.\d{0,2})?$")]
    private static partial Regex Decimal2Regex();

    [GeneratedRegex(@"^\d*(\.\d{0,4})?$")]
    private static partial Regex Decimal4Regex();

    private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox tb)
        {
            return;
        }

        tb.PreviewTextInput -= OnPreviewTextInput;
        DataObject.RemovePastingHandler(tb, OnPaste);

        if ((InputMode)e.NewValue != InputMode.None)
        {
            tb.PreviewTextInput += OnPreviewTextInput;
            DataObject.AddPastingHandler(tb, OnPaste);
        }
    }

    private static void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (sender is not TextBox tb)
        {
            return;
        }

        var nextText = tb.Text.Remove(tb.SelectionStart, tb.SelectionLength).Insert(tb.SelectionStart, e.Text);
        e.Handled = !IsValid(nextText, GetMode(tb));
    }

    private static void OnPaste(object sender, DataObjectPastingEventArgs e)
    {
        if (sender is not TextBox tb || !e.DataObject.GetDataPresent(typeof(string)))
        {
            e.CancelCommand();
            return;
        }

        var pasted = (string)e.DataObject.GetData(typeof(string));
        var nextText = tb.Text.Remove(tb.SelectionStart, tb.SelectionLength).Insert(tb.SelectionStart, pasted);
        if (!IsValid(nextText, GetMode(tb)))
        {
            e.CancelCommand();
        }
    }

    private static bool IsValid(string text, InputMode mode) => mode switch
    {
        InputMode.Integer => IntegerRegex().IsMatch(text),
        InputMode.Decimal2 => Decimal2Regex().IsMatch(text),
        InputMode.Decimal4 => Decimal4Regex().IsMatch(text),
        _ => true
    };
}

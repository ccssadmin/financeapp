using System.Windows;
using System.Windows.Input;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Wpf.Views.Dialogs;

public partial class NomineePickerWindow : Window
{
    private readonly NomineeService _nomineeService;

    public Nominee? SelectedNominee { get; private set; }

    public NomineePickerWindow(NomineeService nomineeService)
    {
        InitializeComponent();
        _nomineeService = nomineeService;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var items = await _nomineeService.SearchAsync(SearchBox.Text);
        NomineesGrid.ItemsSource = items;
    }

    private async void Search_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            await LoadAsync();
        }
    }

    private void NomineesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        ConfirmSelection();
    }

    private void Select_Click(object sender, RoutedEventArgs e)
    {
        ConfirmSelection();
    }

    private void ConfirmSelection()
    {
        if (NomineesGrid.SelectedItem is not Nominee nominee)
        {
            MessageBox.Show(this, "Please select a nominee from the list.", "Nominee Selection", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SelectedNominee = nominee;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}

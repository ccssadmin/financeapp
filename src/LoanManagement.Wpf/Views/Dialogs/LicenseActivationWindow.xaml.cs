using System.Windows;
using System.Windows.Media;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Licensing;

namespace LoanManagement.Wpf.Views.Dialogs;

public partial class LicenseActivationWindow : Window
{
    private readonly LicenseService _licenseService;

    public LicenseEvaluation? LatestEvaluation { get; private set; }

    public LicenseActivationWindow(LicenseService licenseService, LicenseEvaluation currentEvaluation)
    {
        InitializeComponent();
        _licenseService = licenseService;
        UpdateBanner(currentEvaluation);
    }

    private void UpdateBanner(LicenseEvaluation evaluation)
    {
        LatestEvaluation = evaluation;
        StatusText.Text = evaluation.BannerMessage;
        Trial15Radio.IsChecked = evaluation.TrialDays == 15;
        Trial30Radio.IsChecked = evaluation.TrialDays == 30;
        TrialPanel.Visibility = evaluation.Status == "LICENSED" ? Visibility.Collapsed : Visibility.Visible;

        if (evaluation.Status == "LICENSED")
        {
            StatusBanner.Background = new SolidColorBrush(Color.FromRgb(236, 253, 245));
            StatusBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(167, 243, 208));
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(21, 128, 61));
        }
        else if (evaluation.Status == "EXPIRED")
        {
            StatusBanner.Background = new SolidColorBrush(Color.FromRgb(254, 242, 242));
            StatusBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(254, 202, 202));
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(220, 38, 38));
        }
        else
        {
            StatusBanner.Background = new SolidColorBrush(Color.FromRgb(239, 246, 255));
            StatusBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(191, 219, 254));
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(30, 58, 95));
        }
    }

    private async void ApplyTrial_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var days = Trial30Radio.IsChecked == true ? 30 : 15;
            var eval = await _licenseService.SetTrialModelAsync(days);
            UpdateBanner(eval);
            MessageBox.Show(this, $"Trial model updated to {days} days.", "Trial Updated", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Trial Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void Activate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var eval = await _licenseService.ActivateLicenseAsync(LicenseKeyBox.Text);
            UpdateBanner(eval);
            MessageBox.Show(this, eval.BannerMessage, "License Activated", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Activation Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = LatestEvaluation?.IsAccessAllowed == true;
        Close();
    }
}

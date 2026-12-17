using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Licensing;
using LoanManagement.Wpf.Views.Dialogs;

namespace LoanManagement.Wpf.Views;

public partial class LoginWindow : Window
{
    private readonly AuthService _authService;
    private readonly LicenseService _licenseService;
    private readonly int _defaultTrialDays;

    public AppUser? LoggedInUser { get; private set; }
    public LicenseEvaluation? CurrentLicenseEvaluation { get; private set; }

    public LoginWindow(AuthService authService, LicenseService licenseService, int defaultTrialDays = 15)
    {
        InitializeComponent();
        _authService = authService;
        _licenseService = licenseService;
        _defaultTrialDays = defaultTrialDays;
        Loaded += LoginWindow_Loaded;
    }

    private async void LoginWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await _authService.EnsureDefaultAdminAsync();
            await RefreshLicenseStatusAsync();
            PasswordBox.Focus();
        }
        catch (Exception ex)
        {
            ShowError($"Database connection failed: {ex.Message}");
        }
    }

    private async Task RefreshLicenseStatusAsync()
    {
        var eval = await _licenseService.GetStatusAsync(_defaultTrialDays);
        ApplyLicenseEvaluation(eval);
    }

    private void ApplyLicenseEvaluation(LicenseEvaluation eval)
    {
        CurrentLicenseEvaluation = eval;
        LicenseStatusText.Text = eval.BannerMessage;

        if (eval.Status == "LICENSED")
        {
            LicenseBanner.Background = new SolidColorBrush(Color.FromRgb(236, 253, 245));
            LicenseBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(167, 243, 208));
            LicenseStatusText.Foreground = new SolidColorBrush(Color.FromRgb(21, 128, 61));
        }
        else if (eval.Status == "EXPIRED")
        {
            LicenseBanner.Background = new SolidColorBrush(Color.FromRgb(254, 242, 242));
            LicenseBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(254, 202, 202));
            LicenseStatusText.Foreground = new SolidColorBrush(Color.FromRgb(220, 38, 38));
        }
        else
        {
            LicenseBanner.Background = new SolidColorBrush(Color.FromRgb(239, 246, 255));
            LicenseBanner.BorderBrush = new SolidColorBrush(Color.FromRgb(191, 219, 254));
            LicenseStatusText.Foreground = new SolidColorBrush(Color.FromRgb(30, 58, 95));
        }
    }

    private void OpenLicense_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentLicenseEvaluation is null)
        {
            return;
        }

        var dialog = new LicenseActivationWindow(_licenseService, CurrentLicenseEvaluation)
        {
            Owner = this
        };
        dialog.ShowDialog();
        if (dialog.LatestEvaluation is not null)
        {
            ApplyLicenseEvaluation(dialog.LatestEvaluation);
            ErrorText.Visibility = Visibility.Collapsed;
        }
    }

    private async void SignIn_Click(object sender, RoutedEventArgs e)
    {
        await TryLoginAsync();
    }

    private async void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            await TryLoginAsync();
        }
    }

    private async Task TryLoginAsync()
    {
        ErrorText.Visibility = Visibility.Collapsed;

        if (CurrentLicenseEvaluation is null || !CurrentLicenseEvaluation.IsAccessAllowed)
        {
            ShowError("Trial or license has expired. Click 'License Key' to activate a valid 1-year license.");
            return;
        }

        try
        {
            var user = await _authService.LoginAsync(UsernameBox.Text, PasswordBox.Password);
            LoggedInUser = user;
            DialogResult = true;
            Close();
        }
        catch (AppValidationException ex)
        {
            ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            ShowError($"Login failed: {ex.Message}");
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}

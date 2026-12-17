using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using LoanManagement.Application.Interfaces;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Licensing;
using LoanManagement.Wpf.Services;
using LoanManagement.Wpf.Views.Dialogs;

namespace LoanManagement.Wpf.ViewModels;

public sealed record NavigateToModuleMessage(string ModuleKey);

public partial class MainViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboardViewModel;
    private readonly CustomerViewModel _customerViewModel;
    private readonly NomineeViewModel _nomineeViewModel;
    private readonly PlansViewModel _plansViewModel;
    private readonly LedgerViewModel _ledgerViewModel;
    private readonly LoansViewModel _loansViewModel;
    private readonly ReceiptsViewModel _receiptsViewModel;
    private readonly ReportsViewModel _reportsViewModel;
    private readonly MaintenanceViewModel _maintenanceViewModel;
    private readonly CompanyAndUsersViewModel _companyAndUsersViewModel;
    private readonly LicenseService _licenseService;
    private readonly CompanyService _companyService;
    private readonly AuthService _authService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDialogService _dialogService;
    private readonly DispatcherTimer _watchTimer;
    private LicenseEvaluation? _currentLicense;
    private IReadOnlySet<string> _allowedModules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    [ObservableProperty]
    private IModuleViewModel _currentViewModel;

    [ObservableProperty]
    private string _activeModuleKey = "Dashboard";

    [ObservableProperty]
    private string _shopName = "LOAN MANAGEMENT";

    [ObservableProperty]
    private string _liveWatchText = DateTime.Now.ToString("dd-MM-yyyy  hh:mm:ss tt");

    [ObservableProperty]
    private string _loggedInUserDisplay = "User: admin";

    [ObservableProperty]
    private string _licenseStatusBadge = "Trial";

    [ObservableProperty] private bool _canAccessDashboard = true;
    [ObservableProperty] private bool _canAccessCustomer = true;
    [ObservableProperty] private bool _canAccessNominee = true;
    [ObservableProperty] private bool _canAccessPlans = true;
    [ObservableProperty] private bool _canAccessLedger = true;
    [ObservableProperty] private bool _canAccessLoans = true;
    [ObservableProperty] private bool _canAccessReceipts = true;
    [ObservableProperty] private bool _canAccessReports = true;
    [ObservableProperty] private bool _canAccessMaintenance = true;
    [ObservableProperty] private bool _canAccessCompanyUsers = true;

    public MainViewModel(
        DashboardViewModel dashboardViewModel,
        CustomerViewModel customerViewModel,
        NomineeViewModel nomineeViewModel,
        PlansViewModel plansViewModel,
        LedgerViewModel ledgerViewModel,
        LoansViewModel loansViewModel,
        ReceiptsViewModel receiptsViewModel,
        ReportsViewModel reportsViewModel,
        MaintenanceViewModel maintenanceViewModel,
        CompanyAndUsersViewModel companyAndUsersViewModel,
        LicenseService licenseService,
        CompanyService companyService,
        AuthService authService,
        ICurrentUserService currentUserService,
        IDialogService dialogService)
    {
        _dashboardViewModel = dashboardViewModel;
        _customerViewModel = customerViewModel;
        _nomineeViewModel = nomineeViewModel;
        _plansViewModel = plansViewModel;
        _ledgerViewModel = ledgerViewModel;
        _loansViewModel = loansViewModel;
        _receiptsViewModel = receiptsViewModel;
        _reportsViewModel = reportsViewModel;
        _maintenanceViewModel = maintenanceViewModel;
        _companyAndUsersViewModel = companyAndUsersViewModel;
        _licenseService = licenseService;
        _companyService = companyService;
        _authService = authService;
        _currentUserService = currentUserService;
        _dialogService = dialogService;

        _currentViewModel = _dashboardViewModel;

        _watchTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _watchTimer.Tick += (_, _) =>
        {
            LiveWatchText = DateTime.Now.ToString("dd-MM-yyyy  hh:mm:ss tt");
        };
        _watchTimer.Start();

        WeakReferenceMessenger.Default.Register<NavigateToModuleMessage>(this, (_, msg) =>
        {
            _ = NavigateAsync(msg.ModuleKey);
        });

        WeakReferenceMessenger.Default.Register<CompanyUpdatedMessage>(this, (_, msg) =>
        {
            ShopName = msg.ShopName;
        });

        WeakReferenceMessenger.Default.Register<PermissionsUpdatedMessage>(this, (_, _) =>
        {
            _ = RefreshPermissionsAsync();
        });
    }

    public void SetSession(AppUser user, LicenseEvaluation licenseEvaluation)
    {
        _currentUserService.SetCurrentUser(user);
        LoggedInUserDisplay = $"{user.FullName} ({user.Username} • {user.Role})";
        ApplyLicenseBadge(licenseEvaluation);
    }

    private async Task RefreshPermissionsAsync()
    {
        var role = _currentUserService.CurrentUser?.Role ?? "USER";
        _allowedModules = await _authService.GetAllowedModuleKeysAsync(role);

        CanAccessDashboard = _allowedModules.Contains("Dashboard");
        CanAccessCustomer = _allowedModules.Contains("Customer");
        CanAccessNominee = _allowedModules.Contains("Nominee");
        CanAccessPlans = _allowedModules.Contains("Plans");
        CanAccessLedger = _allowedModules.Contains("Ledger");
        CanAccessLoans = _allowedModules.Contains("Loans");
        CanAccessReceipts = _allowedModules.Contains("Receipts");
        CanAccessReports = _allowedModules.Contains("Reports");
        CanAccessMaintenance = _allowedModules.Contains("Maintenance");
        CanAccessCompanyUsers = string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase);
    }

    private void ApplyLicenseBadge(LicenseEvaluation evaluation)
    {
        _currentLicense = evaluation;
        LicenseStatusBadge = evaluation.Status == "LICENSED"
            ? $"Licensed ({evaluation.DaysRemaining}d left)"
            : $"{evaluation.TrialDays}-Day Trial ({evaluation.DaysRemaining}d left)";
    }

    [RelayCommand]
    private void OpenLicenseDialog()
    {
        if (_currentLicense is null)
        {
            return;
        }

        var dialog = new LicenseActivationWindow(_licenseService, _currentLicense)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };
        dialog.ShowDialog();
        if (dialog.LatestEvaluation is not null)
        {
            ApplyLicenseBadge(dialog.LatestEvaluation);
        }
    }

    [RelayCommand]
    private void ExitApplication()
    {
        if (_dialogService.Confirm("Are you sure you want to logout and exit the application?", "Logout / Exit"))
        {
            System.Windows.Application.Current.Shutdown();
        }
    }

    public async Task InitializeAsync()
    {
        try
        {
            var company = await _companyService.GetAsync();
            ShopName = company.ShopName;
        }
        catch
        {
            // Keep fallback shop name if DB lookup fails
        }

        await RefreshPermissionsAsync();
        await NavigateAsync("Dashboard");
    }

    [RelayCommand]
    private async Task NavigateAsync(string moduleKey)
    {
        if (_allowedModules.Count > 0 && !_allowedModules.Contains(moduleKey))
        {
            _dialogService.ShowError($"Access to '{moduleKey}' is restricted for your role.", "Access Restricted");
            return;
        }

        IModuleViewModel target = moduleKey switch
        {
            "Dashboard" => _dashboardViewModel,
            "Customer" => _customerViewModel,
            "Nominee" => _nomineeViewModel,
            "Plans" => _plansViewModel,
            "Ledger" => _ledgerViewModel,
            "Loans" => _loansViewModel,
            "Receipts" => _receiptsViewModel,
            "Reports" => _reportsViewModel,
            "Maintenance" => _maintenanceViewModel,
            "CompanyUsers" => _companyAndUsersViewModel,
            _ => _dashboardViewModel
        };

        ActiveModuleKey = moduleKey;
        CurrentViewModel = target;

        try
        {
            await target.LoadAsync();
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Database load failed: {ex.Message}", "Database Error");
        }
    }
}

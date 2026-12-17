using System.IO;
using System.Text.Json;
using System.Windows;
using LoanManagement.Application.Interfaces;
using LoanManagement.Application.Services;
using LoanManagement.Infrastructure.Data;
using LoanManagement.Infrastructure.Repositories;
using LoanManagement.Infrastructure.Services;
using LoanManagement.Wpf.Services;
using LoanManagement.Wpf.ViewModels;
using LoanManagement.Wpf.Views;
using Microsoft.Extensions.DependencyInjection;

namespace LoanManagement.Wpf;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var (connectionString, defaultTrialDays) = LoadConfig();
        var services = new ServiceCollection();

        // Infrastructure
        var connectionFactory = new NpgsqlConnectionFactory(connectionString);
        services.AddSingleton(connectionFactory);
        services.AddSingleton<IDbConnectionFactory>(connectionFactory);
        services.AddSingleton<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IAttachmentStorageService>(new AttachmentStorageService());
        services.AddSingleton<IDatabaseBackupService>(new PostgresBackupService(connectionString));

        services.AddSingleton<INomineeRepository, NomineeRepository>();
        services.AddSingleton<ICustomerRepository, CustomerRepository>();
        services.AddSingleton<IPlanRepository, PlanRepository>();
        services.AddSingleton<ILedgerGroupRepository, LedgerGroupRepository>();
        services.AddSingleton<ILedgerMasterRepository, LedgerMasterRepository>();
        services.AddSingleton<ILedgerAccountRepository, LedgerAccountRepository>();
        services.AddSingleton<ILoanRepository, LoanRepository>();
        services.AddSingleton<IReceiptRepository, ReceiptRepository>();
        services.AddSingleton<IReportRepository, ReportRepository>();
        services.AddSingleton<IMaintenanceRepository, MaintenanceRepository>();
        services.AddSingleton<IUserRepository, UserRepository>();
        services.AddSingleton<ILicenseRepository, LicenseRepository>();
        services.AddSingleton<ICompanyRepository, CompanyRepository>();
        services.AddSingleton<IDashboardRepository, DashboardRepository>();

        // Application Services
        services.AddSingleton<NomineeService>();
        services.AddSingleton<CustomerService>();
        services.AddSingleton<PlanService>();
        services.AddSingleton<LedgerAccountService>();
        services.AddSingleton<LoanService>();
        services.AddSingleton<ReceiptService>();
        services.AddSingleton<ReportService>();
        services.AddSingleton<MaintenanceService>();
        services.AddSingleton<AuthService>();
        services.AddSingleton<LicenseService>();
        services.AddSingleton<CompanyService>();
        services.AddSingleton<DashboardService>();

        // WPF Services & ViewModels
        services.AddSingleton<IDialogService, WpfDialogService>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<CustomerViewModel>();
        services.AddSingleton<NomineeViewModel>();
        services.AddSingleton<PlansViewModel>();
        services.AddSingleton<LedgerViewModel>();
        services.AddSingleton<LoansViewModel>();
        services.AddSingleton<ReceiptsViewModel>();
        services.AddSingleton<ReportsViewModel>();
        services.AddSingleton<MaintenanceViewModel>();
        services.AddSingleton<CompanyAndUsersViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        _serviceProvider = services.BuildServiceProvider();

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var loginWindow = new LoginWindow(
            _serviceProvider.GetRequiredService<AuthService>(),
            _serviceProvider.GetRequiredService<LicenseService>(),
            defaultTrialDays);

        if (loginWindow.ShowDialog() != true || loginWindow.LoggedInUser is null || loginWindow.CurrentLicenseEvaluation is null)
        {
            Shutdown();
            return;
        }

        var currentUserService = _serviceProvider.GetRequiredService<ICurrentUserService>();
        currentUserService.SetCurrentUser(loginWindow.LoggedInUser);

        var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();
        mainViewModel.SetSession(loginWindow.LoggedInUser, loginWindow.CurrentLicenseEvaluation);

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private static (string ConnectionString, int DefaultTrialDays) LoadConfig()
    {
        const string fallbackConn = "Host=localhost;Port=5432;Database=loan_management_db;Username=postgres;Password=postgres";
        var configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(configPath))
        {
            return (fallbackConn, 15);
        }

        using var stream = File.OpenRead(configPath);
        using var doc = JsonDocument.Parse(stream);

        var conn = fallbackConn;
        if (doc.RootElement.TryGetProperty("ConnectionStrings", out var csSection) &&
            csSection.TryGetProperty("DefaultConnection", out var defaultConn))
        {
            var value = defaultConn.GetString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                conn = value;
            }
        }

        var trialDays = 15;
        if (doc.RootElement.TryGetProperty("Licensing", out var licSection) &&
            licSection.TryGetProperty("DefaultTrialDays", out var trialProp) &&
            trialProp.TryGetInt32(out var parsedDays) &&
            parsedDays is (15 or 30))
        {
            trialDays = parsedDays;
        }

        return (conn, trialDays);
    }
}

using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Wpf.ViewModels;

public partial class DashboardViewModel : ObservableObject, IModuleViewModel
{
    private readonly DashboardService _dashboardService;
    private readonly CompanyService _companyService;
    private readonly DispatcherTimer _clockTimer;
    private readonly DateTime _sessionStartedAt = DateTime.Now;

    public string Title => "Dashboard — Financial Overview";

    [ObservableProperty] private string _shopName = "Loan Management Finance";
    [ObservableProperty] private string _companyTagline = string.Empty;
    [ObservableProperty] private string _companyTaxSummary = string.Empty;

    [ObservableProperty] private string _liveTimeText = DateTime.Now.ToString("hh:mm:ss tt");
    [ObservableProperty] private string _liveDateText = DateTime.Now.ToString("dddd, dd MMM yyyy");
    [ObservableProperty] private string _sessionDurationText = "Session: 00:00:00";

    [ObservableProperty] private int _totalCustomers;
    [ObservableProperty] private int _totalNominees;
    [ObservableProperty] private int _activeLoansCount;
    [ObservableProperty] private int _closedLoansCount;
    [ObservableProperty] private decimal _totalLoanDisbursed;
    [ObservableProperty] private decimal _totalCashHandover;
    [ObservableProperty] private decimal _totalCollected;
    [ObservableProperty] private decimal _totalLateFeeCollected;
    [ObservableProperty] private decimal _totalPending;
    [ObservableProperty] private decimal _todayCollection;
    [ObservableProperty] private int _todayReceiptsCount;
    [ObservableProperty] private decimal _todayDisbursed;
    [ObservableProperty] private int _overdueInstallmentsCount;
    [ObservableProperty] private decimal _overdueAmount;
    [ObservableProperty] private double _recoveryPercentage;
    [ObservableProperty] private string _lastUpdatedText = string.Empty;

    public ObservableCollection<DailyCollectionPoint> DailyCollections { get; } = [];
    public ObservableCollection<ModeBreakdownItem> ModeBreakdowns { get; } = [];
    public ObservableCollection<PlanBreakdownItem> PlanBreakdowns { get; } = [];
    public ObservableCollection<RecentReceiptItem> RecentReceipts { get; } = [];
    public ObservableCollection<UpcomingDueItem> UpcomingDues { get; } = [];

    public DashboardViewModel(DashboardService dashboardService, CompanyService companyService)
    {
        _dashboardService = dashboardService;
        _companyService = companyService;

        _clockTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        LiveTimeText = now.ToString("hh:mm:ss tt");
        LiveDateText = now.ToString("dddd, dd MMM yyyy");
        var elapsed = now - _sessionStartedAt;
        SessionDurationText = $"Session: {(int)elapsed.TotalHours:D2}:{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        var company = await _companyService.GetAsync();
        ShopName = company.ShopName;
        CompanyTagline = company.Tagline ?? string.Empty;
        var taxParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(company.TinNumber)) taxParts.Add($"TIN: {company.TinNumber}");
        if (!string.IsNullOrWhiteSpace(company.PanNumber)) taxParts.Add($"PAN: {company.PanNumber}");
        if (!string.IsNullOrWhiteSpace(company.GstinNumber)) taxParts.Add($"GSTIN: {company.GstinNumber}");
        CompanyTaxSummary = taxParts.Count > 0 ? string.Join("  |  ", taxParts) : "Configure TIN / PAN / GSTIN in Company Profile";

        var summary = await _dashboardService.GetSummaryAsync();
        TotalCustomers = summary.TotalCustomers;
        TotalNominees = summary.TotalNominees;
        ActiveLoansCount = summary.ActiveLoansCount;
        ClosedLoansCount = summary.ClosedLoansCount;
        TotalLoanDisbursed = summary.TotalLoanDisbursed;
        TotalCashHandover = summary.TotalCashHandover;
        TotalCollected = summary.TotalCollected;
        TotalLateFeeCollected = summary.TotalLateFeeCollected;
        TotalPending = summary.TotalPending;
        TodayCollection = summary.TodayCollection;
        TodayReceiptsCount = summary.TodayReceiptsCount;
        TodayDisbursed = summary.TodayDisbursed;
        OverdueInstallmentsCount = summary.OverdueInstallmentsCount;
        OverdueAmount = summary.OverdueAmount;

        var totalCollectable = summary.TotalCollected + summary.TotalPending;
        RecoveryPercentage = totalCollectable > 0
            ? Math.Round((double)(summary.TotalCollected / totalCollectable) * 100.0, 1)
            : 0;

        DailyCollections.Clear();
        foreach (var pt in summary.DailyCollections) DailyCollections.Add(pt);

        ModeBreakdowns.Clear();
        foreach (var m in summary.ModeBreakdowns) ModeBreakdowns.Add(m);

        PlanBreakdowns.Clear();
        foreach (var p in summary.PlanBreakdowns) PlanBreakdowns.Add(p);

        RecentReceipts.Clear();
        foreach (var r in summary.RecentReceipts) RecentReceipts.Add(r);

        UpcomingDues.Clear();
        foreach (var d in summary.UpcomingDues) UpcomingDues.Add(d);

        LastUpdatedText = $"Last refreshed: {DateTime.Now:hh:mm:ss tt}";
    }
}

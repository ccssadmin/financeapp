using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Wpf.Services;

namespace LoanManagement.Wpf.ViewModels;

public partial class ReportsViewModel : ObservableObject, IModuleViewModel
{
    private readonly ReportService _reportService;
    private readonly LedgerAccountService _ledgerAccountService;
    private readonly IDialogService _dialogService;
    private List<LedgerAccount> _allActiveAccounts = [];

    public string Title => "Reports";

    public ObservableCollection<CollectionReportRow> Collections { get; } = [];
    public ObservableCollection<LoanDisbursementReportRow> Disbursements { get; } = [];
    public ObservableCollection<PendingInstallmentReportRow> PendingInstallments { get; } = [];
    public ObservableCollection<CustomerOutstandingReportRow> OutstandingLoans { get; } = [];
    public ObservableCollection<DayBookRow> DayBookRows { get; } = [];

    public ObservableCollection<string> CollectionModeFilters { get; } = ["ALL"];
    public ObservableCollection<LedgerGroup> LedgerGroupFilters { get; } = [];
    public ObservableCollection<LedgerAccount> LedgerAccountFilters { get; } = [];

    [ObservableProperty]
    private LedgerGroup? _selectedLedgerGroupFilter;

    [ObservableProperty]
    private LedgerAccount? _selectedLedgerAccountFilter;

    // Day Book totals
    [ObservableProperty] private decimal _dayBookOpeningBalance;
    [ObservableProperty] private decimal _dayBookTotalDebit;
    [ObservableProperty] private decimal _dayBookTotalCredit;
    [ObservableProperty] private decimal _dayBookClosingBalance;
    private DayBookReportResult? _lastDayBookResult;

    [ObservableProperty]
    private DateTime _fromDate = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    [ObservableProperty]
    private DateTime _toDate = DateTime.Today;

    [ObservableProperty]
    private string _selectedCollectionMode = "ALL";

    [ObservableProperty]
    private bool _overdueOnly = true;

    [ObservableProperty]
    private string _outstandingSearchText = string.Empty;

    // Collection totals
    [ObservableProperty] private decimal _totalCollectionCash;
    [ObservableProperty] private decimal _totalCollectionGpay;
    [ObservableProperty] private decimal _totalCollectionLateFee;
    [ObservableProperty] private decimal _totalCollectionAmount;

    // Disbursement totals
    [ObservableProperty] private int _totalLoansCount;
    [ObservableProperty] private decimal _totalDisbursedLoanAmount;
    [ObservableProperty] private decimal _totalDisbursedDeductionAndDoc;
    [ObservableProperty] private decimal _totalDisbursedHandover;

    // Pending / Overdue totals
    [ObservableProperty] private int _totalPendingInstallmentsCount;
    [ObservableProperty] private decimal _totalPendingInstallmentAmount;

    // Outstanding totals
    [ObservableProperty] private decimal _totalOutstandingLoanAmount;
    [ObservableProperty] private decimal _totalOutstandingPaid;
    [ObservableProperty] private decimal _totalOutstandingBalance;

    public ReportsViewModel(
        ReportService reportService,
        LedgerAccountService ledgerAccountService,
        IDialogService dialogService)
    {
        _reportService = reportService;
        _ledgerAccountService = ledgerAccountService;
        _dialogService = dialogService;
    }

    public async Task LoadAsync()
    {
        var accounts = await _ledgerAccountService.GetHandoverAccountsAsync();
        var prevMode = SelectedCollectionMode;
        CollectionModeFilters.Clear();
        CollectionModeFilters.Add("ALL");
        foreach (var acc in accounts)
        {
            CollectionModeFilters.Add(acc.AccountName);
        }

        SelectedCollectionMode = CollectionModeFilters.Contains(prevMode) ? prevMode : "ALL";

        var groups = (await _ledgerAccountService.GetActiveGroupsAsync())
            .OrderBy(g => g.GroupName, StringComparer.OrdinalIgnoreCase)
            .ToList();
        _allActiveAccounts = (await _ledgerAccountService.SearchAsync(null))
            .Where(a => a.IsActive)
            .OrderBy(a => a.AccountName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var prevGroupId = SelectedLedgerGroupFilter?.Id;
        LedgerGroupFilters.Clear();
        LedgerGroupFilters.Add(new LedgerGroup { Id = 0, GroupName = "ALL" });
        foreach (var g in groups)
        {
            LedgerGroupFilters.Add(g);
        }

        SelectedLedgerGroupFilter = prevGroupId.HasValue
            ? LedgerGroupFilters.FirstOrDefault(g => g.Id == prevGroupId.Value) ?? LedgerGroupFilters[0]
            : LedgerGroupFilters[0];

        PopulateAccountFilters();
        await RefreshAllReportsAsync();
    }

    partial void OnSelectedLedgerGroupFilterChanged(LedgerGroup? value)
    {
        PopulateAccountFilters();
    }

    private void PopulateAccountFilters()
    {
        var groupId = SelectedLedgerGroupFilter?.Id ?? 0;
        IEnumerable<LedgerAccount> filtered = groupId > 0
            ? _allActiveAccounts.Where(a => a.LedgerGroupId == groupId)
            : _allActiveAccounts;

        LedgerAccountFilters.Clear();
        LedgerAccountFilters.Add(new LedgerAccount { Id = 0, AccountName = "ALL" });
        foreach (var acc in filtered)
        {
            LedgerAccountFilters.Add(acc);
        }

        SelectedLedgerAccountFilter = LedgerAccountFilters[0];
    }

    [RelayCommand]
    private async Task RefreshAllReportsAsync()
    {
        try
        {
            var from = DateOnly.FromDateTime(FromDate);
            var to = DateOnly.FromDateTime(ToDate);

            var collections = await _reportService.GetCollectionsAsync(from, to, SelectedCollectionMode);
            Collections.Clear();
            foreach (var row in collections) Collections.Add(row);
            TotalCollectionCash = collections.Sum(x => x.CashAmount);
            TotalCollectionGpay = collections.Sum(x => x.GpayAmount);
            TotalCollectionLateFee = collections.Sum(x => x.LateFee);
            TotalCollectionAmount = collections.Sum(x => x.TotalAmount);

            var disbursements = await _reportService.GetDisbursementsAsync(from, to);
            Disbursements.Clear();
            foreach (var row in disbursements) Disbursements.Add(row);
            TotalLoansCount = disbursements.Count;
            TotalDisbursedLoanAmount = disbursements.Sum(x => x.LoanAmount);
            TotalDisbursedDeductionAndDoc = disbursements.Sum(x => x.Deduction + x.DocCharges);
            TotalDisbursedHandover = disbursements.Sum(x => x.CashHandover);

            var pending = await _reportService.GetPendingInstallmentsAsync(to, OverdueOnly);
            PendingInstallments.Clear();
            foreach (var row in pending) PendingInstallments.Add(row);
            TotalPendingInstallmentsCount = pending.Count;
            TotalPendingInstallmentAmount = pending.Sum(x => x.PendingAmount);

            var outstanding = await _reportService.GetCustomerOutstandingAsync(OutstandingSearchText);
            OutstandingLoans.Clear();
            foreach (var row in outstanding) OutstandingLoans.Add(row);
            TotalOutstandingLoanAmount = outstanding.Sum(x => x.LoanAmount);
            TotalOutstandingPaid = outstanding.Sum(x => x.TotalPaidAmount);
            TotalOutstandingBalance = outstanding.Sum(x => x.PendingAmount);

            await LoadDayBookInternalAsync(from, to);
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to load reports: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task GetDayBookReportAsync()
    {
        try
        {
            await LoadDayBookInternalAsync(DateOnly.FromDateTime(FromDate), DateOnly.FromDateTime(ToDate));
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to load Day Book report: {ex.Message}");
        }
    }

    [RelayCommand]
    private void PrintDayBookReport()
    {
        if (_lastDayBookResult is null)
        {
            _dialogService.ShowError("Click 'Get Report' first to load the Day Book report.");
            return;
        }

        _dialogService.ShowDayBookPrintPreview(
            DateOnly.FromDateTime(FromDate),
            DateOnly.FromDateTime(ToDate),
            SelectedLedgerGroupFilter?.GroupName ?? "ALL",
            SelectedLedgerAccountFilter?.AccountName ?? "ALL",
            _lastDayBookResult);
    }

    private async Task LoadDayBookInternalAsync(DateOnly from, DateOnly to)
    {
        var groupId = SelectedLedgerGroupFilter?.Id > 0 ? SelectedLedgerGroupFilter.Id : (long?)null;
        var accountId = SelectedLedgerAccountFilter?.Id > 0 ? SelectedLedgerAccountFilter.Id : (long?)null;

        var result = await _reportService.GetDayBookAsync(from, to, groupId, accountId);
        _lastDayBookResult = result;

        DayBookRows.Clear();
        foreach (var row in result.Rows)
        {
            DayBookRows.Add(row);
        }

        DayBookOpeningBalance = result.OpeningBalance;
        DayBookTotalDebit = result.TotalDebit;
        DayBookTotalCredit = result.TotalCredit;
        DayBookClosingBalance = result.ClosingBalance;
    }
}

using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Domain.Services;
using LoanManagement.Wpf.Services;

namespace LoanManagement.Wpf.ViewModels;

public partial class LoansViewModel : ObservableObject, IModuleViewModel
{
    private readonly LoanService _loanService;
    private readonly CustomerService _customerService;
    private readonly PlanService _planService;
    private readonly LedgerAccountService _ledgerAccountService;
    private readonly IDialogService _dialogService;
    private List<Customer> _allCustomers = [];

    public string Title => "Entry — Loans";

    public ObservableCollection<Customer> Customers { get; } = [];
    public ObservableCollection<Plan> Plans { get; } = [];
    public ObservableCollection<Loan> Loans { get; } = [];
    public ObservableCollection<LoanInstallment> Installments { get; } = [];
    public ObservableCollection<LedgerAccount> HandoverAccounts { get; } = [];

    [ObservableProperty]
    private Loan? _selectedLoan;

    [ObservableProperty]
    private string _loanNo = "LN0001";

    [ObservableProperty]
    private string _customerFilterText = string.Empty;

    [ObservableProperty]
    private Customer? _selectedCustomer;

    [ObservableProperty]
    private Plan? _selectedPlan;

    [ObservableProperty]
    private DateTime _loanDate = DateTime.Today;

    [ObservableProperty]
    private string _firstDueDateDisplay = string.Empty;

    [ObservableProperty]
    private string _loanAmountText = string.Empty;

    [ObservableProperty]
    private string _deductionText = string.Empty;

    [ObservableProperty]
    private string _docChargesText = string.Empty;

    [ObservableProperty]
    private string _cashHandoverDisplay = string.Empty;

    [ObservableProperty]
    private string _durationText = string.Empty;

    [ObservableProperty]
    private string _installmentAmountText = string.Empty;

    [ObservableProperty]
    private LedgerAccount? _selectedHandoverAccount;

    [ObservableProperty]
    private string _remarks = string.Empty;

    [ObservableProperty]
    private bool _showRemarksField;

    [ObservableProperty]
    private string _searchText = string.Empty;

    public LoansViewModel(
        LoanService loanService,
        CustomerService customerService,
        PlanService planService,
        LedgerAccountService ledgerAccountService,
        IDialogService dialogService)
    {
        _loanService = loanService;
        _customerService = customerService;
        _planService = planService;
        _ledgerAccountService = ledgerAccountService;
        _dialogService = dialogService;
    }

    public async Task LoadAsync()
    {
        _allCustomers = (await _customerService.SearchAsync(null)).ToList();
        ApplyCustomerFilter();

        var plans = await _planService.GetAllAsync();
        var prevPlanId = SelectedPlan?.Id;
        Plans.Clear();
        foreach (var p in plans)
        {
            Plans.Add(p);
        }

        if (prevPlanId.HasValue)
        {
            SelectedPlan = Plans.FirstOrDefault(p => p.Id == prevPlanId.Value);
        }

        var handoverAccounts = await _ledgerAccountService.GetHandoverAccountsAsync();
        var prevAccountId = SelectedHandoverAccount?.Id;
        HandoverAccounts.Clear();
        foreach (var acc in handoverAccounts)
        {
            HandoverAccounts.Add(acc);
        }

        if (prevAccountId.HasValue)
        {
            SelectedHandoverAccount = HandoverAccounts.FirstOrDefault(a => a.Id == prevAccountId.Value);
        }
        else if (HandoverAccounts.Count > 0)
        {
            SelectedHandoverAccount = HandoverAccounts[0];
        }

        await RefreshLoansAsync();
        LoanNo = await _loanService.GetNextLoanNoAsync();
        RecalculatePreview();
    }

    partial void OnCustomerFilterTextChanged(string value)
    {
        ApplyCustomerFilter();
    }

    private void ApplyCustomerFilter()
    {
        var prevCustId = SelectedCustomer?.Id;
        var filter = (CustomerFilterText ?? string.Empty).Trim();

        IEnumerable<Customer> filtered = _allCustomers;
        if (!string.IsNullOrEmpty(filter))
        {
            filtered = _allCustomers.Where(c =>
                c.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                c.CustomerId.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                (c.Mobile1?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Mobile2?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        Customers.Clear();
        foreach (var c in filtered)
        {
            Customers.Add(c);
        }

        if (prevCustId.HasValue && Customers.Any(c => c.Id == prevCustId.Value))
        {
            SelectedCustomer = Customers.First(c => c.Id == prevCustId.Value);
        }
        else if (!string.IsNullOrEmpty(filter) && Customers.Count == 1)
        {
            SelectedCustomer = Customers[0];
        }
    }

    private async Task RefreshLoansAsync()
    {
        var loans = await _loanService.SearchAsync(SearchText);
        Loans.Clear();
        foreach (var l in loans)
        {
            Loans.Add(l);
        }
    }

    partial void OnSelectedPlanChanged(Plan? value)
    {
        RecalculatePreview();
    }

    partial void OnSelectedHandoverAccountChanged(LedgerAccount? value)
    {
        ShowRemarksField = value is not null &&
            !string.Equals(value.AccountName, "CASH", StringComparison.OrdinalIgnoreCase);
        if (!ShowRemarksField)
        {
            Remarks = string.Empty;
        }
    }

    partial void OnLoanDateChanged(DateTime value) => RecalculatePreview();
    partial void OnLoanAmountTextChanged(string value) => RecalculatePreview();
    partial void OnDeductionTextChanged(string value) => RecalculatePreview();
    partial void OnDocChargesTextChanged(string value) => RecalculatePreview();

    partial void OnSelectedLoanChanged(Loan? value)
    {
        if (value is null)
        {
            Installments.Clear();
            return;
        }

        _ = LoadInstallmentsForSelectedLoanAsync(value.Id);
    }

    private async Task LoadInstallmentsForSelectedLoanAsync(long loanId)
    {
        var rows = await _loanService.GetInstallmentsAsync(loanId);
        Installments.Clear();
        foreach (var row in rows)
        {
            Installments.Add(row);
        }
    }

    private void RecalculatePreview()
    {
        if (string.IsNullOrWhiteSpace(LoanAmountText))
        {
            CashHandoverDisplay = string.Empty;
        }
        else if (TryParseDecimal(LoanAmountText, out var loanAmt) &&
                 TryParseOptionalDecimal(DeductionText, out var deduction) &&
                 TryParseOptionalDecimal(DocChargesText, out var docCharges))
        {
            var handover = LoanDomainCalculator.CalculateCashHandover(loanAmt, deduction, docCharges);
            CashHandoverDisplay = handover.ToString("0.00", CultureInfo.InvariantCulture);
        }

        if (SelectedPlan is null)
        {
            FirstDueDateDisplay = string.Empty;
            return;
        }

        try
        {
            var firstDue = LoanDomainCalculator.CalculateFirstDueDate(SelectedPlan.Name, DateOnly.FromDateTime(LoanDate));
            FirstDueDateDisplay = firstDue.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
        }
        catch
        {
            FirstDueDateDisplay = "Unsupported Plan Rule";
        }
    }

    [RelayCommand]
    private async Task SearchAsync() => await RefreshLoansAsync();

    [RelayCommand]
    private async Task ResetFormAsync()
    {
        SelectedLoan = null;
        CustomerFilterText = string.Empty;
        SelectedCustomer = null;
        SelectedPlan = null;
        LoanDate = DateTime.Today;
        FirstDueDateDisplay = string.Empty;
        LoanAmountText = string.Empty;
        DeductionText = string.Empty;
        DocChargesText = string.Empty;
        CashHandoverDisplay = string.Empty;
        DurationText = string.Empty;
        InstallmentAmountText = string.Empty;
        SelectedHandoverAccount = HandoverAccounts.FirstOrDefault();
        Remarks = string.Empty;
        SearchText = string.Empty;
        Installments.Clear();
        LoanNo = await _loanService.GetNextLoanNoAsync();
        await RefreshLoansAsync();
    }

    [RelayCommand]
    private async Task CreateLoanAsync()
    {
        try
        {
            if (SelectedCustomer is null)
            {
                _dialogService.ShowError("Please select a Customer.");
                return;
            }

            if (SelectedPlan is null)
            {
                _dialogService.ShowError("Please select a Plan.");
                return;
            }

            if (SelectedHandoverAccount is null)
            {
                _dialogService.ShowError("Please select a Cash Handover Mode (Ledger Account).");
                return;
            }

            if (!TryParseDecimal(LoanAmountText, out var loanAmount) ||
                !TryParseOptionalDecimal(DeductionText, out var deduction) ||
                !TryParseOptionalDecimal(DocChargesText, out var docCharges) ||
                !TryParseDecimal(InstallmentAmountText, out var installmentAmount))
            {
                _dialogService.ShowError("Please enter valid numeric amounts.");
                return;
            }

            if (!int.TryParse(DurationText.Trim(), out var duration))
            {
                _dialogService.ShowError("Duration must be a whole number.");
                return;
            }

            if (!_dialogService.Confirm("Are you sure to confirm the details?", "Confirm Loan"))
            {
                return;
            }

            var loan = new Loan
            {
                LoanNo = LoanNo,
                CustomerId = SelectedCustomer.Id,
                PlanId = SelectedPlan.Id,
                LoanDate = DateOnly.FromDateTime(LoanDate),
                LoanAmount = loanAmount,
                Deduction = deduction,
                DocCharges = docCharges,
                Duration = duration,
                InstallmentAmount = installmentAmount,
                HandoverMode = SelectedHandoverAccount.AccountName,
                HandoverLedgerAccountId = SelectedHandoverAccount.Id,
                Remarks = ShowRemarksField ? Remarks : null
            };

            var created = await _loanService.CreateLoanAsync(loan);
            await ResetFormAsync();
            SelectedLoan = Loans.FirstOrDefault(l => l.Id == created.Id);
            _dialogService.ShowInfo($"Loan '{created.LoanNo}' created. First Due Date: {created.FirstDueDate:dd-MM-yyyy}.");
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to create loan: {ex.Message}");
        }
    }

    private static bool TryParseDecimal(string? input, out decimal value)
        => decimal.TryParse((input ?? string.Empty).Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out value);

    private static bool TryParseOptionalDecimal(string? input, out decimal value)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            value = 0m;
            return true;
        }

        return decimal.TryParse(input.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}

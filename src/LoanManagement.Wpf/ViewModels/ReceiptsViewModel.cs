using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Wpf.Services;

namespace LoanManagement.Wpf.ViewModels;

public partial class ReceiptsViewModel : ObservableObject, IModuleViewModel
{
    private readonly ReceiptService _receiptService;
    private readonly LedgerAccountService _ledgerAccountService;
    private readonly IDialogService _dialogService;

    public string Title => "Entry — Receipts";

    public ObservableCollection<Customer> MatchingCustomers { get; } = [];
    public ObservableCollection<LoanPaymentSummary> CustomerLoans { get; } = [];
    public ObservableCollection<LoanInstallment> LoanInstallments { get; } = [];
    public ObservableCollection<Receipt> LoanReceipts { get; } = [];
    public ObservableCollection<Receipt> AllReceipts { get; } = [];
    public ObservableCollection<LedgerAccount> PaymentAccounts { get; } = [];

    [ObservableProperty]
    private LedgerAccount? _selectedPaymentAccount;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _receiptHistorySearchText = string.Empty;

    [ObservableProperty]
    private Customer? _selectedCustomer;

    [ObservableProperty]
    private LoanPaymentSummary? _selectedLoanSummary;

    [ObservableProperty]
    private Receipt? _selectedLoanReceipt;

    [ObservableProperty]
    private Receipt? _selectedHistoricalReceipt;

    [ObservableProperty]
    private DateTime _paymentDate = DateTime.Today;

    [ObservableProperty]
    private string _paymentMode = "CASH";

    [ObservableProperty]
    private string _cashAmountText = "0.00";

    [ObservableProperty]
    private string _gpayAmountText = "0.00";

    [ObservableProperty]
    private string _bankAmountText = "0.00";

    [ObservableProperty]
    private string _totalAmountDisplay = "0.00";

    [ObservableProperty]
    private string _lateFeeText = "0.00";

    [ObservableProperty]
    private string _remarks = string.Empty;

    [ObservableProperty]
    private bool _isCashEnabled = true;

    [ObservableProperty]
    private bool _isGpayEnabled;

    [ObservableProperty]
    private bool _isBankEnabled;

    [ObservableProperty]
    private bool _isPaymentBreakup;

    [ObservableProperty]
    private string _overdueStatusMessage = string.Empty;

    public ReceiptsViewModel(
        ReceiptService receiptService,
        LedgerAccountService ledgerAccountService,
        IDialogService dialogService)
    {
        _receiptService = receiptService;
        _ledgerAccountService = ledgerAccountService;
        _dialogService = dialogService;
    }

    public async Task LoadAsync()
    {
        var accounts = await _ledgerAccountService.GetHandoverAccountsAsync();
        var prevAccountId = SelectedPaymentAccount?.Id;
        PaymentAccounts.Clear();
        foreach (var acc in accounts)
        {
            PaymentAccounts.Add(acc);
        }

        if (prevAccountId.HasValue && PaymentAccounts.Any(a => a.Id == prevAccountId.Value))
        {
            SelectedPaymentAccount = PaymentAccounts.First(a => a.Id == prevAccountId.Value);
        }
        else if (PaymentAccounts.Count > 0)
        {
            SelectedPaymentAccount = PaymentAccounts.FirstOrDefault(a => a.AccountName.Equals("CASH", StringComparison.OrdinalIgnoreCase))
                ?? PaymentAccounts[0];
        }

        await SearchCustomersAsync();
        await SearchHistoricalReceiptsAsync();
    }

    [RelayCommand]
    private async Task SearchCustomersAsync()
    {
        var customers = await _receiptService.SearchCustomersAsync(SearchText);
        var prevId = SelectedCustomer?.Id;

        MatchingCustomers.Clear();
        foreach (var c in customers)
        {
            MatchingCustomers.Add(c);
        }

        if (prevId.HasValue && MatchingCustomers.Any(c => c.Id == prevId.Value))
        {
            SelectedCustomer = MatchingCustomers.First(c => c.Id == prevId.Value);
        }
        else if (MatchingCustomers.Count > 0)
        {
            SelectedCustomer = MatchingCustomers[0];
        }
        else
        {
            SelectedCustomer = null;
            CustomerLoans.Clear();
            LoanInstallments.Clear();
            LoanReceipts.Clear();
        }
    }

    [RelayCommand]
    private async Task SearchHistoricalReceiptsAsync()
    {
        var receipts = await _receiptService.SearchReceiptsAsync(ReceiptHistorySearchText);
        AllReceipts.Clear();
        foreach (var r in receipts)
        {
            AllReceipts.Add(r);
        }
    }

    partial void OnSelectedCustomerChanged(Customer? value)
    {
        if (value is null)
        {
            CustomerLoans.Clear();
            SelectedLoanSummary = null;
            return;
        }

        _ = LoadCustomerLoansAsync(value.Id);
    }

    private async Task LoadCustomerLoansAsync(long customerId)
    {
        var loans = await _receiptService.GetCustomerLoanSummariesAsync(customerId);
        var prevLoanId = SelectedLoanSummary?.LoanId;

        CustomerLoans.Clear();
        foreach (var loan in loans)
        {
            CustomerLoans.Add(loan);
        }

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var exactLoanMatch = CustomerLoans.FirstOrDefault(
                l => l.LoanNo.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase));
            if (exactLoanMatch is not null)
            {
                SelectedLoanSummary = exactLoanMatch;
                return;
            }
        }

        if (prevLoanId.HasValue && CustomerLoans.Any(l => l.LoanId == prevLoanId.Value))
        {
            SelectedLoanSummary = CustomerLoans.First(l => l.LoanId == prevLoanId.Value);
        }
        else
        {
            SelectedLoanSummary = CustomerLoans.FirstOrDefault();
        }
    }

    partial void OnSelectedLoanSummaryChanged(LoanPaymentSummary? value)
    {
        if (value is null)
        {
            LoanInstallments.Clear();
            LoanReceipts.Clear();
            OverdueStatusMessage = string.Empty;
            return;
        }

        _ = LoadLoanDetailsAsync(value);
    }

    private async Task LoadLoanDetailsAsync(LoanPaymentSummary summary)
    {
        var installments = await _receiptService.GetLoanInstallmentsAsync(summary.LoanId);
        LoanInstallments.Clear();
        foreach (var inst in installments)
        {
            LoanInstallments.Add(inst);
        }

        var receipts = await _receiptService.GetReceiptsByLoanIdAsync(summary.LoanId);
        LoanReceipts.Clear();
        foreach (var receipt in receipts)
        {
            LoanReceipts.Add(receipt);
        }

        var suggestedAmount = Math.Min(summary.InstallmentAmount, summary.PendingAmount);
        ApplySuggestedPaymentAmount(suggestedAmount);
        UpdateOverdueMessage(summary);
    }

    partial void OnSelectedPaymentAccountChanged(LedgerAccount? value)
    {
        if (value is null || IsPaymentBreakup)
        {
            return;
        }

        PaymentMode = value.AccountName;
    }

    partial void OnPaymentModeChanged(string value)
    {
        var upper = (value ?? "CASH").ToUpperInvariant();
        if (upper == "SPLIT")
        {
            IsCashEnabled = true;
            IsGpayEnabled = true;
            IsBankEnabled = true;
        }
        else if (upper == "CASH")
        {
            IsCashEnabled = true;
            IsGpayEnabled = false;
            IsBankEnabled = false;
        }
        else if (upper == "GPAY")
        {
            IsCashEnabled = false;
            IsGpayEnabled = true;
            IsBankEnabled = false;
        }
        else
        {
            IsCashEnabled = false;
            IsGpayEnabled = false;
            IsBankEnabled = true;
        }

        if (SelectedLoanSummary is not null)
        {
            var suggested = Math.Min(SelectedLoanSummary.InstallmentAmount, SelectedLoanSummary.PendingAmount);
            ApplySuggestedPaymentAmount(suggested);
        }
        else
        {
            if (!IsCashEnabled) CashAmountText = "0.00";
            if (!IsGpayEnabled) GpayAmountText = "0.00";
            if (!IsBankEnabled) BankAmountText = "0.00";
        }
        RecalculateTotalAmount();
    }

    partial void OnIsPaymentBreakupChanged(bool value)
    {
        if (value)
        {
            PaymentMode = "SPLIT";
        }
        else
        {
            PaymentMode = SelectedPaymentAccount?.AccountName ?? "CASH";
        }
    }

    partial void OnCashAmountTextChanged(string value) => RecalculateTotalAmount();
    partial void OnGpayAmountTextChanged(string value) => RecalculateTotalAmount();
    partial void OnBankAmountTextChanged(string value) => RecalculateTotalAmount();

    private void RecalculateTotalAmount()
    {
        TryParseOptionalDecimal(CashAmountText, out var c);
        TryParseOptionalDecimal(GpayAmountText, out var g);
        TryParseOptionalDecimal(BankAmountText, out var b);
        TotalAmountDisplay = (c + g + b).ToString("0.00", CultureInfo.InvariantCulture);
    }

    partial void OnPaymentDateChanged(DateTime value)
    {
        if (SelectedLoanSummary is not null)
        {
            UpdateOverdueMessage(SelectedLoanSummary);
        }
    }

    private void ApplySuggestedPaymentAmount(decimal suggestedAmount)
    {
        if (IsPaymentBreakup || PaymentMode.Equals("CASH", StringComparison.OrdinalIgnoreCase))
        {
            CashAmountText = suggestedAmount.ToString("0.00", CultureInfo.InvariantCulture);
            GpayAmountText = "0.00";
            BankAmountText = "0.00";
        }
        else if (PaymentMode.Equals("GPAY", StringComparison.OrdinalIgnoreCase))
        {
            CashAmountText = "0.00";
            GpayAmountText = suggestedAmount.ToString("0.00", CultureInfo.InvariantCulture);
            BankAmountText = "0.00";
        }
        else
        {
            CashAmountText = "0.00";
            GpayAmountText = "0.00";
            BankAmountText = suggestedAmount.ToString("0.00", CultureInfo.InvariantCulture);
        }

        RecalculateTotalAmount();
    }

    private void UpdateOverdueMessage(LoanPaymentSummary summary)
    {
        var payDate = DateOnly.FromDateTime(PaymentDate);
        if (summary.PendingAmount > 0m && summary.NextDueDate.HasValue && summary.NextDueDate.Value < payDate)
        {
            OverdueStatusMessage = $"Overdue: Next due date {summary.NextDueDate.Value:dd-MM-yyyy} is past. Collect Late Fee if applicable.";
        }
        else
        {
            OverdueStatusMessage = string.Empty;
        }
    }

    [RelayCommand]
    private async Task RecordPaymentAsync()
    {
        if (SelectedLoanSummary is null)
        {
            _dialogService.ShowError("Select a loan first.");
            return;
        }

        if (!TryParseOptionalDecimal(CashAmountText, out var cashAmt) ||
            !TryParseOptionalDecimal(GpayAmountText, out var gpayAmt) ||
            !TryParseOptionalDecimal(BankAmountText, out var bankAmt) ||
            !TryParseOptionalDecimal(LateFeeText, out var lateFee))
        {
            _dialogService.ShowError("Enter valid numeric values for CASH, GPAY, BANK, and Late Fee.");
            return;
        }

        try
        {
            var receipt = await _receiptService.RecordPaymentAsync(
                SelectedLoanSummary.LoanId,
                DateOnly.FromDateTime(PaymentDate),
                PaymentMode,
                cashAmt,
                gpayAmt,
                bankAmt,
                lateFee,
                Remarks);

            LateFeeText = "0.00";
            Remarks = string.Empty;

            if (SelectedCustomer is not null)
            {
                await LoadCustomerLoansAsync(SelectedCustomer.Id);
            }
            await SearchHistoricalReceiptsAsync();

            _dialogService.ShowReceiptPrintPreview(receipt);
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to record payment: {ex.Message}");
        }
    }

    [RelayCommand]
    private void ReprintSelectedLoanReceipt()
    {
        if (SelectedLoanReceipt is null)
        {
            _dialogService.ShowError("Select a receipt from Payment History to print.");
            return;
        }

        _dialogService.ShowReceiptPrintPreview(SelectedLoanReceipt);
    }

    [RelayCommand]
    private void ReprintHistoricalReceipt()
    {
        if (SelectedHistoricalReceipt is null)
        {
            _dialogService.ShowError("Select a receipt from Historical Receipts to print.");
            return;
        }

        _dialogService.ShowReceiptPrintPreview(SelectedHistoricalReceipt);
    }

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

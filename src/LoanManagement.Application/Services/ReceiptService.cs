using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Application.Services;

public sealed class ReceiptService
{
    private readonly IReceiptRepository _receiptRepository;
    private readonly ILoanRepository _loanRepository;

    public ReceiptService(IReceiptRepository receiptRepository, ILoanRepository loanRepository)
    {
        _receiptRepository = receiptRepository;
        _loanRepository = loanRepository;
    }

    public Task<IReadOnlyList<Customer>> SearchCustomersAsync(string? searchText, CancellationToken cancellationToken = default)
        => _receiptRepository.SearchCustomersForReceiptAsync(searchText, cancellationToken);

    public Task<IReadOnlyList<LoanPaymentSummary>> GetCustomerLoanSummariesAsync(long customerId, CancellationToken cancellationToken = default)
        => _loanRepository.GetCustomerLoanSummariesAsync(customerId, cancellationToken);

    public Task<IReadOnlyList<LoanInstallment>> GetLoanInstallmentsAsync(long loanId, CancellationToken cancellationToken = default)
        => _loanRepository.GetInstallmentsByLoanIdAsync(loanId, cancellationToken);

    public Task<IReadOnlyList<Receipt>> GetReceiptsByLoanIdAsync(long loanId, CancellationToken cancellationToken = default)
        => _receiptRepository.GetByLoanIdAsync(loanId, cancellationToken);

    public Task<IReadOnlyList<Receipt>> SearchReceiptsAsync(string? searchText, CancellationToken cancellationToken = default)
        => _receiptRepository.SearchReceiptsAsync(searchText, cancellationToken);

    public Task<Receipt?> GetReceiptByIdAsync(long receiptId, CancellationToken cancellationToken = default)
        => _receiptRepository.GetByIdAsync(receiptId, cancellationToken);

    public Task<Receipt> RecordPaymentAsync(
        long loanId,
        DateOnly paymentDate,
        string paymentMode,
        decimal cashAmount,
        decimal gpayAmount,
        decimal lateFee,
        string? remarks,
        CancellationToken cancellationToken = default)
        => RecordPaymentAsync(loanId, paymentDate, paymentMode, cashAmount, gpayAmount, 0m, lateFee, remarks, cancellationToken);

    public async Task<Receipt> RecordPaymentAsync(
        long loanId,
        DateOnly paymentDate,
        string paymentMode,
        decimal cashAmount,
        decimal gpayAmount,
        decimal bankAmount,
        decimal lateFee,
        string? remarks,
        CancellationToken cancellationToken = default)
    {
        if (loanId <= 0)
        {
            throw new AppValidationException("Select a loan before recording payment.");
        }

        var trimmedMode = (paymentMode ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmedMode))
        {
            throw new AppValidationException("Payment mode is mandatory.");
        }

        var normalizedUpper = trimmedMode.ToUpperInvariant();
        var normalizedMode = normalizedUpper is ("CASH" or "GPAY" or "BANK" or "BOTH" or "SPLIT")
            ? normalizedUpper
            : trimmedMode;

        if (cashAmount < 0 || gpayAmount < 0 || bankAmount < 0 || lateFee < 0)
        {
            throw new AppValidationException("Amounts cannot be negative.");
        }

        ValidationHelper.ValidateMaxTwoDecimals(cashAmount, "CASH Amount");
        ValidationHelper.ValidateMaxTwoDecimals(gpayAmount, "GPAY Amount");
        ValidationHelper.ValidateMaxTwoDecimals(bankAmount, "BANK Amount");
        ValidationHelper.ValidateMaxTwoDecimals(lateFee, "Late Fee");

        switch (normalizedMode)
        {
            case "CASH":
                gpayAmount = 0m;
                bankAmount = 0m;
                break;
            case "GPAY":
                cashAmount = 0m;
                bankAmount = 0m;
                break;
            case "BANK":
                cashAmount = 0m;
                gpayAmount = 0m;
                break;
            case "BOTH":
                bankAmount = 0m;
                if (cashAmount <= 0 || gpayAmount <= 0)
                {
                    throw new AppValidationException("When mode is BOTH, enter positive amounts for both CASH and GPAY.");
                }
                break;
            case "SPLIT":
                // Any combination of CASH, GPAY, and BANK >= 0 is allowed as long as total > 0.
                break;
            default:
                // Specific Bank / Ledger Account name selected from Cash-in-Hand / Bank Accounts
                cashAmount = 0m;
                gpayAmount = 0m;
                break;
        }

        var totalCollected = cashAmount + gpayAmount + bankAmount;
        if (totalCollected <= 0)
        {
            throw new AppValidationException("Payment amount must be greater than zero.");
        }

        if (totalCollected < lateFee)
        {
            throw new AppValidationException("Total payment amount cannot be less than Late Fee.");
        }

        return await _receiptRepository.CreatePaymentReceiptTransactionAsync(
            loanId,
            paymentDate,
            normalizedMode,
            cashAmount,
            gpayAmount,
            bankAmount,
            lateFee,
            string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim(),
            cancellationToken);
    }
}

using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;
using LoanManagement.Domain.Services;

namespace LoanManagement.Application.Services;

public sealed class LoanService
{
    private readonly ILoanRepository _loanRepository;
    private readonly IPlanRepository _planRepository;
    private readonly ICustomerRepository _customerRepository;

    public LoanService(
        ILoanRepository loanRepository,
        IPlanRepository planRepository,
        ICustomerRepository customerRepository)
    {
        _loanRepository = loanRepository;
        _planRepository = planRepository;
        _customerRepository = customerRepository;
    }

    public Task<IReadOnlyList<Loan>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
        => _loanRepository.SearchAsync(searchText, cancellationToken);

    public Task<IReadOnlyList<LoanInstallment>> GetInstallmentsAsync(long loanId, CancellationToken cancellationToken = default)
        => _loanRepository.GetInstallmentsByLoanIdAsync(loanId, cancellationToken);

    public Task<string> GetNextLoanNoAsync(CancellationToken cancellationToken = default)
        => _loanRepository.GetNextLoanNoAsync(cancellationToken);

    public async Task<Loan> CreateLoanAsync(Loan loan, CancellationToken cancellationToken = default)
    {
        if (loan.CustomerId <= 0)
        {
            throw new AppValidationException("Customer selection is mandatory.");
        }

        var customer = await _customerRepository.GetByIdAsync(loan.CustomerId, cancellationToken)
            ?? throw new AppValidationException("Selected customer does not exist.");

        if (loan.PlanId <= 0)
        {
            throw new AppValidationException("Plan selection is mandatory.");
        }

        var plan = await _planRepository.GetByIdAsync(loan.PlanId, cancellationToken)
            ?? throw new AppValidationException("Selected plan does not exist.");

        if (loan.LoanAmount <= 0)
        {
            throw new AppValidationException("Loan Amount must be greater than zero.");
        }

        if (loan.Deduction < 0 || loan.DocCharges < 0)
        {
            throw new AppValidationException("Deduction and Doc Charges cannot be negative.");
        }

        ValidationHelper.ValidateMaxTwoDecimals(loan.LoanAmount, "Loan Amount");
        ValidationHelper.ValidateMaxTwoDecimals(loan.Deduction, "Deduction");
        ValidationHelper.ValidateMaxTwoDecimals(loan.DocCharges, "Doc Charges");
        ValidationHelper.ValidateMaxTwoDecimals(loan.InstallmentAmount, "Installment Rs");

        if (loan.Duration <= 0)
        {
            throw new AppValidationException("Duration must be greater than zero.");
        }

        if (loan.InstallmentAmount <= 0)
        {
            throw new AppValidationException("Installment Rs must be greater than zero.");
        }

        var cashHandover = LoanDomainCalculator.CalculateCashHandover(loan.LoanAmount, loan.Deduction, loan.DocCharges);
        if (cashHandover < 0)
        {
            throw new AppValidationException("Cash Handover cannot be negative.");
        }

        var normalizedMode = NormalizeMode(loan.HandoverMode);
        var (cashAmt, gpayAmt) = ResolveHandoverAmounts(normalizedMode, cashHandover, loan.HandoverCashAmount, loan.HandoverGpayAmount);

        DateOnly firstDueDate;
        IReadOnlyList<LoanInstallment> schedule;
        try
        {
            firstDueDate = LoanDomainCalculator.CalculateFirstDueDate(plan.Name, loan.LoanDate);
            schedule = LoanDomainCalculator.GenerateInstallmentSchedule(0, plan.Name, loan.LoanDate, loan.Duration, loan.InstallmentAmount);
        }
        catch (InvalidOperationException ex)
        {
            throw new AppValidationException(ex.Message);
        }

        loan.LoanNo = string.IsNullOrWhiteSpace(loan.LoanNo)
            ? await _loanRepository.GetNextLoanNoAsync(cancellationToken)
            : loan.LoanNo.Trim().ToUpperInvariant();
        loan.CustomerName = customer.Name;
        loan.CustomerCode = customer.CustomerId;
        loan.PlanName = plan.Name;
        loan.FirstDueDate = firstDueDate;
        loan.LoanAmount = decimal.Round(loan.LoanAmount, 2, MidpointRounding.AwayFromZero);
        loan.Deduction = decimal.Round(loan.Deduction, 2, MidpointRounding.AwayFromZero);
        loan.DocCharges = decimal.Round(loan.DocCharges, 2, MidpointRounding.AwayFromZero);
        loan.CashHandover = cashHandover;
        loan.InstallmentAmount = decimal.Round(loan.InstallmentAmount, 2, MidpointRounding.AwayFromZero);
        loan.HandoverMode = normalizedMode;
        loan.HandoverCashAmount = cashAmt;
        loan.HandoverGpayAmount = gpayAmt;
        loan.Remarks = string.IsNullOrWhiteSpace(loan.Remarks) ? null : loan.Remarks.Trim();
        loan.Status = "ACTIVE";

        return await _loanRepository.CreateWithScheduleAsync(loan, schedule, cancellationToken);
    }

    private static string NormalizeMode(string? mode)
    {
        var trimmed = (mode ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new AppValidationException("Cash Handover Mode selection is mandatory.");
        }

        if (trimmed.Equals("CASH", StringComparison.OrdinalIgnoreCase)) return "CASH";
        if (trimmed.Equals("GPAY", StringComparison.OrdinalIgnoreCase)) return "GPAY";
        if (trimmed.Equals("BOTH", StringComparison.OrdinalIgnoreCase)) return "BOTH";
        return trimmed;
    }

    private static (decimal Cash, decimal Gpay) ResolveHandoverAmounts(
        string mode,
        decimal cashHandover,
        decimal enteredCash,
        decimal enteredGpay)
    {
        if (mode == "CASH")
        {
            return (cashHandover, 0m);
        }

        if (mode == "GPAY")
        {
            return (0m, cashHandover);
        }

        if (mode != "BOTH")
        {
            return (cashHandover, 0m);
        }

        var cash = decimal.Round(enteredCash, 2, MidpointRounding.AwayFromZero);
        var gpay = decimal.Round(enteredGpay, 2, MidpointRounding.AwayFromZero);
        if (cash < 0 || gpay < 0)
        {
            throw new AppValidationException("CASH and GPAY handover amounts cannot be negative.");
        }

        if (cash + gpay != cashHandover)
        {
            throw new AppValidationException($"CASH ({cash:N2}) + GPAY ({gpay:N2}) must equal Cash Handover ({cashHandover:N2}).");
        }

        return (cash, gpay);
    }
}

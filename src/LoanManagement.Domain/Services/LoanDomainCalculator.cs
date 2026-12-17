using LoanManagement.Domain.Entities;

namespace LoanManagement.Domain.Services;

public sealed record LoanPlanDefaults(
    decimal LoanAmount,
    decimal Deduction,
    decimal DocCharges,
    decimal CashHandover,
    int Duration,
    decimal InstallmentAmount);

public static class LoanDomainCalculator
{
    public static decimal CalculateCashHandover(decimal loanAmount, decimal deduction, decimal docCharges)
    {
        return decimal.Round(loanAmount - (deduction + docCharges), 2, MidpointRounding.AwayFromZero);
    }

    public static LoanPlanDefaults? GetExcelPlanDefaults(string planName)
    {
        if (string.Equals(planName, "Daily", StringComparison.OrdinalIgnoreCase))
        {
            return new LoanPlanDefaults(
                LoanAmount: 10000m,
                Deduction: 1000m,
                DocCharges: 50m,
                CashHandover: 8950m,
                Duration: 100,
                InstallmentAmount: 100m);
        }

        if (string.Equals(planName, "Weekly", StringComparison.OrdinalIgnoreCase))
        {
            return new LoanPlanDefaults(
                LoanAmount: 10000m,
                Deduction: 1000m,
                DocCharges: 100m,
                CashHandover: 8900m,
                Duration: 10,
                InstallmentAmount: 1000m);
        }

        return null;
    }

    public static DateOnly CalculateFirstDueDate(string planName, DateOnly loanDate)
    {
        return GetDueDateIntervalDays(planName) switch
        {
            1 => loanDate.AddDays(1),
            7 => loanDate.AddDays(7),
            _ => throw new InvalidOperationException($"Unsupported plan schedule '{planName}'. Expected 'Daily' or 'Weekly'.")
        };
    }

    public static IReadOnlyList<LoanInstallment> GenerateInstallmentSchedule(
        long loanId,
        string planName,
        DateOnly loanDate,
        int duration,
        decimal installmentAmount)
    {
        if (duration <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be greater than zero.");
        }

        if (installmentAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(installmentAmount), "Installment amount must be greater than zero.");
        }

        var intervalDays = GetDueDateIntervalDays(planName);
        var roundedInstallment = decimal.Round(installmentAmount, 2, MidpointRounding.AwayFromZero);
        var schedule = new List<LoanInstallment>(duration);

        for (var i = 1; i <= duration; i++)
        {
            schedule.Add(new LoanInstallment
            {
                LoanId = loanId,
                InstallmentNo = i,
                DueDate = loanDate.AddDays(i * intervalDays),
                DueAmount = roundedInstallment,
                PaidAmount = 0m,
                LateFeePaid = 0m,
                Status = "PENDING"
            });
        }

        return schedule;
    }

    private static int GetDueDateIntervalDays(string planName)
    {
        if (string.Equals(planName, "Daily", StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        if (string.Equals(planName, "Weekly", StringComparison.OrdinalIgnoreCase))
        {
            return 7;
        }

        throw new InvalidOperationException(
            $"Plan '{planName}' does not have a defined Excel due-date rule. Only 'Daily' and 'Weekly' due-date rules are specified.");
    }
}

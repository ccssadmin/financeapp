using LoanManagement.Domain.Services;
using Xunit;

namespace LoanManagement.Tests;

public sealed class DomainCalculatorTests
{
    [Fact]
    public void DailyLoanExample_MatchesExcelValuesAndDueDates()
    {
        var defaults = LoanDomainCalculator.GetExcelPlanDefaults("Daily");
        Assert.NotNull(defaults);
        Assert.Equal(10000m, defaults!.LoanAmount);
        Assert.Equal(1000m, defaults.Deduction);
        Assert.Equal(50m, defaults.DocCharges);
        Assert.Equal(8950m, defaults.CashHandover);
        Assert.Equal(100, defaults.Duration);
        Assert.Equal(100m, defaults.InstallmentAmount);

        var calculatedHandover = LoanDomainCalculator.CalculateCashHandover(10000m, 1000m, 50m);
        Assert.Equal(8950m, calculatedHandover);

        var loanDate = new DateOnly(2026, 11, 24);
        var firstDue = LoanDomainCalculator.CalculateFirstDueDate("Daily", loanDate);
        Assert.Equal(new DateOnly(2026, 11, 25), firstDue);

        var schedule = LoanDomainCalculator.GenerateInstallmentSchedule(1, "Daily", loanDate, 100, 100m);
        Assert.Equal(100, schedule.Count);
        Assert.Equal(new DateOnly(2026, 11, 25), schedule[0].DueDate);
        Assert.Equal(new DateOnly(2026, 11, 26), schedule[1].DueDate);
        Assert.Equal(new DateOnly(2027, 3, 4), schedule[^1].DueDate);
    }

    [Fact]
    public void WeeklyLoanExample_MatchesExcelValuesAndDueDates()
    {
        var defaults = LoanDomainCalculator.GetExcelPlanDefaults("Weekly");
        Assert.NotNull(defaults);
        Assert.Equal(10000m, defaults!.LoanAmount);
        Assert.Equal(1000m, defaults.Deduction);
        Assert.Equal(100m, defaults.DocCharges);
        Assert.Equal(8900m, defaults.CashHandover);
        Assert.Equal(10, defaults.Duration);
        Assert.Equal(1000m, defaults.InstallmentAmount);

        var calculatedHandover = LoanDomainCalculator.CalculateCashHandover(10000m, 1000m, 100m);
        Assert.Equal(8900m, calculatedHandover);

        // Excel example: Loan Date 24/11/2026 -> First Due Date 01/12/2026
        var loanDate = new DateOnly(2026, 11, 24);
        var firstDue = LoanDomainCalculator.CalculateFirstDueDate("Weekly", loanDate);
        Assert.Equal(new DateOnly(2026, 12, 1), firstDue);

        var schedule = LoanDomainCalculator.GenerateInstallmentSchedule(1, "Weekly", loanDate, 10, 1000m);
        Assert.Equal(10, schedule.Count);
        Assert.Equal(new DateOnly(2026, 12, 1), schedule[0].DueDate);
        Assert.Equal(new DateOnly(2026, 12, 8), schedule[1].DueDate);
        Assert.Equal(new DateOnly(2027, 2, 2), schedule[^1].DueDate);
    }

    [Fact]
    public void Calculator_RejectsUnsupportedPlanOrInvalidScheduleArguments()
    {
        Assert.Null(LoanDomainCalculator.GetExcelPlanDefaults("Monthly"));
        Assert.Throws<InvalidOperationException>(() =>
            LoanDomainCalculator.CalculateFirstDueDate("Monthly", new DateOnly(2026, 11, 24)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            LoanDomainCalculator.GenerateInstallmentSchedule(1, "Daily", new DateOnly(2026, 11, 24), 0, 100m));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            LoanDomainCalculator.GenerateInstallmentSchedule(1, "Daily", new DateOnly(2026, 11, 24), 10, 0m));
    }

    [Fact]
    public void CustomerIdFormatter_GeneratesAlphanumericIds_LoanNos_AndReceiptNos()
    {
        Assert.Equal("CUS01", CustomerIdFormatter.FormatNext([]));
        Assert.Equal("CUS02", CustomerIdFormatter.FormatNext(["CUS01"]));
        Assert.Equal("CUS10", CustomerIdFormatter.FormatNext(["CUS01", "CUS09"]));
        Assert.Equal("CUS100", CustomerIdFormatter.FormatNext(["CUS99"]));

        Assert.Equal("LN0001", CustomerIdFormatter.FormatNextLoanNo([]));
        Assert.Equal("LN0010", CustomerIdFormatter.FormatNextLoanNo(["LN0001", "LN0009"]));

        Assert.Equal("REC0001", CustomerIdFormatter.FormatNextReceiptNo([]));
        Assert.Equal("REC0005", CustomerIdFormatter.FormatNextReceiptNo(["REC0004"]));
    }
}

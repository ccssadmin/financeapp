using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Tests.Fakes;
using Xunit;

namespace LoanManagement.Tests;

public sealed class LoanServiceTests
{
    private static (LoanService Service, FakeLoanRepository LoanRepo) CreateSut()
    {
        var loanRepo = new FakeLoanRepository();
        var planRepo = new FakePlanRepository();
        planRepo.Items.Add(new Plan { Id = 1, Name = "Daily", Roi = 0.02m, Duration = 100 });
        planRepo.Items.Add(new Plan { Id = 2, Name = "Weekly", Duration = 10 });
        planRepo.Items.Add(new Plan { Id = 3, Name = "Monthly", Duration = 12 });

        var customerRepo = new FakeCustomerRepository();
        customerRepo.Items.Add(new Customer
        {
            Id = 1,
            CustomerId = "CUS01",
            Name = "Ramesh",
            PermanentAddress = "Madurai",
            NomineeId = 1
        });

        return (new LoanService(loanRepo, planRepo, customerRepo), loanRepo);
    }

    [Fact]
    public async Task CreateLoanAsync_DailyCash_CalculatesHandoverAnd100DailyInstallments()
    {
        var (service, loanRepo) = CreateSut();

        var created = await service.CreateLoanAsync(new Loan
        {
            CustomerId = 1,
            PlanId = 1,
            LoanDate = new DateOnly(2026, 11, 24),
            LoanAmount = 10000m,
            Deduction = 1000m,
            DocCharges = 50m,
            Duration = 100,
            InstallmentAmount = 100m,
            HandoverMode = "cash"
        });

        Assert.Equal("LN0001", created.LoanNo);
        Assert.Equal(8950m, created.CashHandover);
        Assert.Equal("CASH", created.HandoverMode);
        Assert.Equal(8950m, created.HandoverCashAmount);
        Assert.Equal(0m, created.HandoverGpayAmount);
        Assert.Equal(new DateOnly(2026, 11, 25), created.FirstDueDate);
        Assert.Equal(100, loanRepo.Installments.Count);
    }

    [Fact]
    public async Task CreateLoanAsync_WeeklyBoth_MatchesExcelExampleDatesAndSplit()
    {
        var (service, loanRepo) = CreateSut();

        var created = await service.CreateLoanAsync(new Loan
        {
            CustomerId = 1,
            PlanId = 2,
            LoanDate = new DateOnly(2026, 11, 24),
            LoanAmount = 10000m,
            Deduction = 1000m,
            DocCharges = 100m,
            Duration = 10,
            InstallmentAmount = 1000m,
            HandoverMode = "BOTH",
            HandoverCashAmount = 4900m,
            HandoverGpayAmount = 4000m
        });

        Assert.Equal(8900m, created.CashHandover);
        Assert.Equal(new DateOnly(2026, 12, 1), created.FirstDueDate);
        Assert.Equal(10, loanRepo.Installments.Count);
        Assert.Equal(new DateOnly(2026, 12, 1), loanRepo.Installments[0].DueDate);
        Assert.Equal(new DateOnly(2026, 12, 8), loanRepo.Installments[1].DueDate);
    }

    [Fact]
    public async Task CreateLoanAsync_GpayMode_AssignsFullHandoverToGpay()
    {
        var (service, _) = CreateSut();

        var created = await service.CreateLoanAsync(new Loan
        {
            CustomerId = 1,
            PlanId = 2,
            LoanDate = new DateOnly(2026, 11, 24),
            LoanAmount = 10000m,
            Deduction = 1000m,
            DocCharges = 100m,
            Duration = 10,
            InstallmentAmount = 1000m,
            HandoverMode = "GPAY"
        });

        Assert.Equal(0m, created.HandoverCashAmount);
        Assert.Equal(8900m, created.HandoverGpayAmount);
    }

    [Fact]
    public async Task CreateLoanAsync_RejectsInvalidInputsAndMismatchedSplit()
    {
        var (service, _) = CreateSut();

        await Assert.ThrowsAsync<AppValidationException>(() => service.CreateLoanAsync(new Loan
        {
            CustomerId = 999,
            PlanId = 1,
            LoanDate = new DateOnly(2026, 11, 24),
            LoanAmount = 10000m,
            Duration = 100,
            InstallmentAmount = 100m,
            HandoverMode = "CASH"
        }));

        await Assert.ThrowsAsync<AppValidationException>(() => service.CreateLoanAsync(new Loan
        {
            CustomerId = 1,
            PlanId = 3, // Unsupported schedule name 'Monthly'
            LoanDate = new DateOnly(2026, 11, 24),
            LoanAmount = 10000m,
            Duration = 12,
            InstallmentAmount = 1000m,
            HandoverMode = "CASH"
        }));

        await Assert.ThrowsAsync<AppValidationException>(() => service.CreateLoanAsync(new Loan
        {
            CustomerId = 1,
            PlanId = 2,
            LoanDate = new DateOnly(2026, 11, 24),
            LoanAmount = 1000m,
            Deduction = 900m,
            DocCharges = 200m, // Negative Cash Handover
            Duration = 10,
            InstallmentAmount = 100m,
            HandoverMode = "CASH"
        }));

        await Assert.ThrowsAsync<AppValidationException>(() => service.CreateLoanAsync(new Loan
        {
            CustomerId = 1,
            PlanId = 2,
            LoanDate = new DateOnly(2026, 11, 24),
            LoanAmount = 10000m,
            Deduction = 1000m,
            DocCharges = 100m,
            Duration = 10,
            InstallmentAmount = 1000m,
            HandoverMode = "BOTH",
            HandoverCashAmount = 4000m,
            HandoverGpayAmount = 4000m // Sums to 8000 instead of 8900
        }));
    }
}

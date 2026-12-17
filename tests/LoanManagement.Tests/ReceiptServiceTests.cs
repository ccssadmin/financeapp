using LoanManagement.Application.Services;
using LoanManagement.Tests.Fakes;
using Xunit;

namespace LoanManagement.Tests;

public sealed class ReceiptServiceTests
{
    [Fact]
    public async Task RecordPaymentAsync_CashMode_ZeroesGpayAndRecordsReceipt()
    {
        var receiptRepo = new FakeReceiptRepository();
        var service = new ReceiptService(receiptRepo, new FakeLoanRepository());

        var receipt = await service.RecordPaymentAsync(
            loanId: 1,
            paymentDate: new DateOnly(2026, 12, 1),
            paymentMode: "cash",
            cashAmount: 1000m,
            gpayAmount: 500m,
            lateFee: 0m,
            remarks: "  Paid on time  ");

        Assert.Equal("CASH", receipt.PaymentMode);
        Assert.Equal(1000m, receipt.CashAmount);
        Assert.Equal(0m, receipt.GpayAmount);
        Assert.Equal(1000m, receipt.InstallmentPaidAmount);
        Assert.Equal("Paid on time", receipt.Remarks);
    }

    [Fact]
    public async Task RecordPaymentAsync_GpayMode_ZeroesCashAndHandlesLateFee()
    {
        var receiptRepo = new FakeReceiptRepository();
        var service = new ReceiptService(receiptRepo, new FakeLoanRepository());

        var receipt = await service.RecordPaymentAsync(
            loanId: 1,
            paymentDate: new DateOnly(2026, 12, 5),
            paymentMode: "GPAY",
            cashAmount: 200m,
            gpayAmount: 1050m,
            lateFee: 50m,
            remarks: null);

        Assert.Equal("GPAY", receipt.PaymentMode);
        Assert.Equal(0m, receipt.CashAmount);
        Assert.Equal(1050m, receipt.GpayAmount);
        Assert.Equal(50m, receipt.LateFee);
        Assert.Equal(1000m, receipt.InstallmentPaidAmount);
    }

    [Fact]
    public async Task RecordPaymentAsync_BothMode_RequiresPositiveCashAndGpay()
    {
        var receiptRepo = new FakeReceiptRepository();
        var service = new ReceiptService(receiptRepo, new FakeLoanRepository());

        await Assert.ThrowsAsync<AppValidationException>(() => service.RecordPaymentAsync(
            1, new DateOnly(2026, 12, 5), "BOTH", 1000m, 0m, 0m, null));

        var receipt = await service.RecordPaymentAsync(
            1, new DateOnly(2026, 12, 5), "BOTH", 600m, 450m, 50m, null);

        Assert.Equal(600m, receipt.CashAmount);
        Assert.Equal(450m, receipt.GpayAmount);
        Assert.Equal(1000m, receipt.InstallmentPaidAmount);
        Assert.Equal(50m, receipt.LateFee);
    }

    [Fact]
    public async Task RecordPaymentAsync_BankAndSplitModes_SumCashGpayAndBankAmounts()
    {
        var receiptRepo = new FakeReceiptRepository();
        var service = new ReceiptService(receiptRepo, new FakeLoanRepository());

        var bankOnly = await service.RecordPaymentAsync(
            1, new DateOnly(2026, 12, 5), "BANK", 100m, 200m, 1000m, 0m, null);
        Assert.Equal("BANK", bankOnly.PaymentMode);
        Assert.Equal(0m, bankOnly.CashAmount);
        Assert.Equal(0m, bankOnly.GpayAmount);
        Assert.Equal(1000m, bankOnly.BankAmount);
        Assert.Equal(1000m, bankOnly.TotalAmount);

        var split = await service.RecordPaymentAsync(
            1, new DateOnly(2026, 12, 6), "SPLIT", 300m, 400m, 350m, 50m, "Split payment");
        Assert.Equal("SPLIT", split.PaymentMode);
        Assert.Equal(300m, split.CashAmount);
        Assert.Equal(400m, split.GpayAmount);
        Assert.Equal(350m, split.BankAmount);
        Assert.Equal(50m, split.LateFee);
        Assert.Equal(1000m, split.InstallmentPaidAmount);
        Assert.Equal(1050m, split.TotalAmount);

        var namedBank = await service.RecordPaymentAsync(
            1, new DateOnly(2026, 12, 7), "SBI Bank", 100m, 200m, 1000m, 0m, null);
        Assert.Equal("SBI Bank", namedBank.PaymentMode);
        Assert.Equal(0m, namedBank.CashAmount);
        Assert.Equal(0m, namedBank.GpayAmount);
        Assert.Equal(1000m, namedBank.BankAmount);
    }

    [Theory]
    [InlineData(0, "CASH", 100, 0, 0, "Select a loan before recording payment.")]
    [InlineData(1, "", 100, 0, 0, "Payment mode is mandatory.")]
    [InlineData(1, "CASH", -10, 0, 0, "Amounts cannot be negative.")]
    [InlineData(1, "CASH", 0, 0, 0, "Payment amount must be greater than zero.")]
    [InlineData(1, "CASH", 40, 0, 50, "Total payment amount cannot be less than Late Fee.")]
    public async Task RecordPaymentAsync_RejectsInvalidPaymentRequests(
        long loanId,
        string mode,
        decimal cash,
        decimal gpay,
        decimal lateFee,
        string expectedMessage)
    {
        var service = new ReceiptService(new FakeReceiptRepository(), new FakeLoanRepository());

        var ex = await Assert.ThrowsAsync<AppValidationException>(() => service.RecordPaymentAsync(
            loanId,
            new DateOnly(2026, 12, 1),
            mode,
            cash,
            gpay,
            lateFee,
            null));

        Assert.Equal(expectedMessage, ex.Message);
    }
}

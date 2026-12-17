using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Tests.Fakes;
using Xunit;

namespace LoanManagement.Tests;

public sealed class ReportServiceTests
{
    [Fact]
    public async Task GetCollectionsAsync_NormalizesModeFilter_AndFiltersByDate()
    {
        var repo = new FakeReportRepository();
        repo.Collections.Add(new CollectionReportRow
        {
            ReceiptNo = "REC0001",
            PaymentDate = new DateOnly(2026, 12, 1),
            PaymentMode = "CASH",
            CashAmount = 100m,
            TotalAmount = 100m
        });
        repo.Collections.Add(new CollectionReportRow
        {
            ReceiptNo = "REC0002",
            PaymentDate = new DateOnly(2026, 12, 2),
            PaymentMode = "GPAY",
            GpayAmount = 200m,
            TotalAmount = 200m
        });

        var service = new ReportService(repo);

        var all = await service.GetCollectionsAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5), "ALL");
        Assert.Null(repo.LastPaymentModeFilter);
        Assert.Equal(2, all.Count);

        var gpayOnly = await service.GetCollectionsAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5), "GPAY");
        Assert.Equal("GPAY", repo.LastPaymentModeFilter);
        Assert.Single(gpayOnly);

        await service.GetCollectionsAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5), "SBI Bank");
        Assert.Equal("SBI Bank", repo.LastPaymentModeFilter);
    }

    [Fact]
    public async Task Reports_RejectInvalidDateRanges()
    {
        var service = new ReportService(new FakeReportRepository());

        await Assert.ThrowsAsync<AppValidationException>(() =>
            service.GetCollectionsAsync(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 1), "ALL"));

        await Assert.ThrowsAsync<AppValidationException>(() =>
            service.GetDisbursementsAsync(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 1)));

        await Assert.ThrowsAsync<AppValidationException>(() =>
            service.GetDayBookAsync(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 1), null, null));
    }
}

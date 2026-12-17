using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Tests.Fakes;
using Xunit;

namespace LoanManagement.Tests;

public sealed class CompanyAndDashboardTests
{
    [Fact]
    public async Task CompanyService_RequiresShopName_AndNormalizesTaxFields()
    {
        var repo = new FakeCompanyRepository();
        var service = new CompanyService(repo);

        await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new CompanyProfile { ShopName = "   " }));

        var saved = await service.SaveAsync(new CompanyProfile
        {
            ShopName = "  Sri Murugan Finance  ",
            TinNumber = " 33abc1234 ",
            PanNumber = " abcde1234f ",
            GstinNumber = " 33abcde1234f1z5 "
        });

        Assert.Equal("Sri Murugan Finance", saved.ShopName);
        Assert.Equal("33ABC1234", saved.TinNumber);
        Assert.Equal("ABCDE1234F", saved.PanNumber);
        Assert.Equal("33ABCDE1234F1Z5", saved.GstinNumber);
    }

    [Fact]
    public async Task DashboardService_ComputesChartHeightsAndModePercentages()
    {
        var repo = new FakeDashboardRepository
        {
            Summary = new DashboardSummary
            {
                TotalCustomers = 10,
                ActiveLoansCount = 4,
                DailyCollections =
                [
                    new DailyCollectionPoint { Date = new DateOnly(2026, 12, 16), Amount = 1000m },
                    new DailyCollectionPoint { Date = new DateOnly(2026, 12, 17), Amount = 500m }
                ],
                ModeBreakdowns =
                [
                    new ModeBreakdownItem { ModeName = "CASH", Amount = 3000m },
                    new ModeBreakdownItem { ModeName = "GPAY", Amount = 1000m }
                ],
                PlanBreakdowns =
                [
                    new PlanBreakdownItem { PlanName = "Daily", LoanCount = 3, TotalLoanAmount = 30000m }
                ]
            }
        };

        var service = new DashboardService(repo);
        var result = await service.GetSummaryAsync(new DateOnly(2026, 12, 17));

        Assert.Equal(120.0, result.DailyCollections[0].BarHeight);
        Assert.Equal(60.0, result.DailyCollections[1].BarHeight);
        Assert.Equal(75.0, result.ModeBreakdowns[0].Percentage);
        Assert.Equal(25.0, result.ModeBreakdowns[1].Percentage);
        Assert.Equal(220.0, result.PlanBreakdowns[0].BarWidth);
    }
}

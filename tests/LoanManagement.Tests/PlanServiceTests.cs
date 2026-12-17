using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Tests.Fakes;
using Xunit;

namespace LoanManagement.Tests;

public sealed class PlanServiceTests
{
    [Fact]
    public async Task SaveAsync_CreatesAndUpdatesPlan_WithOptionalRoiAndDuration()
    {
        var repo = new FakePlanRepository();
        var service = new PlanService(repo);

        var daily = await service.SaveAsync(new Plan
        {
            Name = "  Daily  ",
            Roi = 0.02m,
            Duration = 100
        });
        Assert.Equal("Daily", daily.Name);
        Assert.Equal(0.02m, daily.Roi);
        Assert.Equal(100, daily.Duration);

        var optionalOnly = await service.SaveAsync(new Plan
        {
            Name = "Custom",
            Roi = null,
            Duration = null
        });
        Assert.Null(optionalOnly.Roi);
        Assert.Null(optionalOnly.Duration);

        optionalOnly.Duration = 50;
        await service.SaveAsync(optionalOnly);
        Assert.Equal(2, (await service.GetAllAsync()).Count);
    }

    [Theory]
    [InlineData("", 0.02, 100, "Plan Name is mandatory.")]
    [InlineData("Daily", -0.01, 100, "ROI cannot be negative.")]
    [InlineData("Daily", 0.02, 0, "Duration must be greater than zero.")]
    public async Task SaveAsync_RejectsInvalidPlan(string name, double? roi, int? duration, string expectedMessage)
    {
        var service = new PlanService(new FakePlanRepository());

        var ex = await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new Plan
        {
            Name = name,
            Roi = roi.HasValue ? (decimal)roi.Value : null,
            Duration = duration
        }));

        Assert.Equal(expectedMessage, ex.Message);
    }

    [Fact]
    public async Task DeleteAsync_ValidatesId_AndRemovesPlan()
    {
        var repo = new FakePlanRepository();
        var service = new PlanService(repo);

        await Assert.ThrowsAsync<AppValidationException>(() => service.DeleteAsync(0));

        var plan = await service.SaveAsync(new Plan { Name = "Daily", Roi = 0.02m, Duration = 100 });
        await service.DeleteAsync(plan.Id);
        Assert.Empty(repo.Items);
    }
}

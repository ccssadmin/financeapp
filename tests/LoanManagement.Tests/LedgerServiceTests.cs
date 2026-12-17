using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Tests.Fakes;
using Xunit;

namespace LoanManagement.Tests;

public sealed class LedgerServiceTests
{
    private static (LedgerAccountService Service, FakeLedgerAccountRepository AccountRepo) CreateSut()
    {
        var groupRepo = new FakeLedgerGroupRepository();
        groupRepo.Items.Add(new LedgerGroup { Id = 1, GroupCode = "G018", GroupName = "Cash-in-Hand", Nature = "Asset", IsActive = true });
        groupRepo.Items.Add(new LedgerGroup { Id = 2, GroupCode = "G017", GroupName = "Bank Accounts", Nature = "Asset", IsActive = true });
        groupRepo.Items.Add(new LedgerGroup { Id = 3, GroupCode = "LEGACY_1", GroupName = "Old Group", Nature = "Asset", IsActive = false });

        var masterRepo = new FakeLedgerMasterRepository();
        var accountRepo = new FakeLedgerAccountRepository();
        return (new LedgerAccountService(accountRepo, groupRepo, masterRepo), accountRepo);
    }

    [Fact]
    public async Task GetActiveGroupsAsync_ReturnsOnlyActiveGroups()
    {
        var (service, _) = CreateSut();

        var groups = await service.GetActiveGroupsAsync();
        Assert.Equal(2, groups.Count);
        Assert.DoesNotContain(groups, g => !g.IsActive);
    }

    [Fact]
    public async Task SaveAsync_CreatesAndUpdatesAccount_WithLedgerGroupDirectly()
    {
        var (service, repo) = CreateSut();

        var saved = await service.SaveAsync(new LedgerAccount
        {
            AccountName = "  CASH ",
            LedgerGroupId = 1,
            OpeningBalance = 500000.13m,
            OpeningDate = new DateOnly(2026, 6, 5),
            IsActive = true
        });

        Assert.Equal("CASH", saved.AccountName);
        Assert.Equal(1, saved.LedgerGroupId);
        Assert.Null(saved.LedgerMasterId);
        Assert.Equal(500000.13m, saved.OpeningBalance);
        Assert.Equal(new DateOnly(2026, 6, 5), saved.OpeningDate);
        Assert.True(saved.IsActive);

        saved.AccountName = "CASH MAIN";
        saved.IsActive = false;
        var updated = await service.SaveAsync(saved);
        Assert.Single(repo.Items);
        Assert.Equal("CASH MAIN", updated.AccountName);
        Assert.False(updated.IsActive);
    }

    [Fact]
    public async Task SaveAsync_RejectsMissingName_InvalidGroup_OrInvalidOpeningBalance()
    {
        var (service, _) = CreateSut();

        await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new LedgerAccount
        {
            AccountName = "",
            LedgerGroupId = 1
        }));

        await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new LedgerAccount
        {
            AccountName = "CASH",
            LedgerGroupId = 0
        }));

        await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new LedgerAccount
        {
            AccountName = "CASH",
            LedgerGroupId = 3 // inactive group
        }));

        await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new LedgerAccount
        {
            AccountName = "CASH",
            LedgerGroupId = 1,
            OpeningBalance = -10m
        }));

        await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new LedgerAccount
        {
            AccountName = "CASH",
            LedgerGroupId = 1,
            OpeningBalance = 500000.126m
        }));
    }

    [Fact]
    public async Task DeleteAsync_RejectsZeroId_AndDeletesAccount()
    {
        var (service, repo) = CreateSut();

        await Assert.ThrowsAsync<AppValidationException>(() => service.DeleteAsync(0));

        var saved = await service.SaveAsync(new LedgerAccount
        {
            AccountName = "GPAY",
            LedgerGroupId = 1,
            OpeningBalance = 0m
        });

        await service.DeleteAsync(saved.Id);
        Assert.Empty(repo.Items);
    }
}

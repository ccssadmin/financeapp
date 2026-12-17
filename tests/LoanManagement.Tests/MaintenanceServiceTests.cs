using LoanManagement.Application.Services;
using LoanManagement.Tests.Fakes;
using Xunit;

namespace LoanManagement.Tests;

public sealed class MaintenanceServiceTests
{
    [Fact]
    public async Task ExecuteCleanupAsync_RejectsWhenNoActivitySelected()
    {
        var service = new MaintenanceService(
            new FakeMaintenanceRepository(),
            new FakeDatabaseBackupService(),
            new FakeAttachmentStorageService());

        await Assert.ThrowsAsync<AppValidationException>(() =>
            service.ExecuteCleanupAsync(false, false, false, true, "C:\\Backups"));
    }

    [Fact]
    public async Task ExecuteCleanupAsync_CreatesSafetyBackup_AndCleansTransactions()
    {
        var repo = new FakeMaintenanceRepository();
        var backup = new FakeDatabaseBackupService();
        var attachments = new FakeAttachmentStorageService();
        var service = new MaintenanceService(repo, backup, attachments);

        var result = await service.ExecuteCleanupAsync(
            cleanTransactionsOnly: true,
            cleanAllOperationalData: false,
            cleanOrphanedAttachments: false,
            createSafetyBackup: true,
            backupDirectory: "C:\\Backups");

        Assert.Equal(1, backup.BackupCallCount);
        Assert.NotNull(result.SafetyBackupPath);
        Assert.True(repo.CleanedTransactions);
        Assert.False(repo.CleanedAllOperational);
        Assert.Equal(4, result.DeletedReceipts);
        Assert.Equal(2, result.DeletedLoans);
    }

    [Fact]
    public async Task ExecuteCleanupAsync_CleansAllOperationalData_AndOrphanedAttachments()
    {
        var repo = new FakeMaintenanceRepository();
        var backup = new FakeDatabaseBackupService();
        var attachments = new FakeAttachmentStorageService { DeletedOrphanedCount = 5 };
        var service = new MaintenanceService(repo, backup, attachments);

        var result = await service.ExecuteCleanupAsync(
            cleanTransactionsOnly: false,
            cleanAllOperationalData: true,
            cleanOrphanedAttachments: true,
            createSafetyBackup: false,
            backupDirectory: "C:\\Backups");

        Assert.Equal(0, backup.BackupCallCount);
        Assert.Null(result.SafetyBackupPath);
        Assert.True(repo.CleanedAllOperational);
        Assert.Equal(1, result.DeletedCustomers);
        Assert.Equal(1, result.DeletedNominees);
        Assert.Equal(3, result.DeletedLedgerAccounts);
        Assert.Equal(5, result.DeletedOrphanedFiles);
    }

    [Fact]
    public async Task CreateBackupAsync_RejectsBlankDirectory_AndCreatesBackup()
    {
        var backup = new FakeDatabaseBackupService();
        var service = new MaintenanceService(
            new FakeMaintenanceRepository(),
            backup,
            new FakeAttachmentStorageService());

        await Assert.ThrowsAsync<AppValidationException>(() => service.CreateBackupAsync(""));

        var created = await service.CreateBackupAsync("C:\\Backups");
        Assert.Equal("loan_management_db_1.sql", created.FileName);
    }
}

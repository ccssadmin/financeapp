using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Application.Services;

public sealed class MaintenanceService
{
    private readonly IMaintenanceRepository _maintenanceRepository;
    private readonly IDatabaseBackupService _backupService;
    private readonly IAttachmentStorageService _attachmentStorageService;

    public MaintenanceService(
        IMaintenanceRepository maintenanceRepository,
        IDatabaseBackupService backupService,
        IAttachmentStorageService attachmentStorageService)
    {
        _maintenanceRepository = maintenanceRepository;
        _backupService = backupService;
        _attachmentStorageService = attachmentStorageService;
    }

    public string DefaultBackupDirectory => _backupService.DefaultBackupDirectory;

    public IReadOnlyList<BackupFileInfo> ListBackups(string backupDirectory)
        => _backupService.ListBackups(backupDirectory);

    public Task<BackupFileInfo> CreateBackupAsync(string backupDirectory, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(backupDirectory))
        {
            throw new AppValidationException("Please select a backup folder.");
        }

        return _backupService.CreateBackupAsync(backupDirectory.Trim(), cancellationToken);
    }

    public void DeleteBackup(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new AppValidationException("Select a backup file to delete.");
        }

        _backupService.DeleteBackup(filePath);
    }

    public void OpenBackupFolder(string backupDirectory)
        => _backupService.OpenBackupFolder(backupDirectory);

    public async Task<CleanupResult> ExecuteCleanupAsync(
        bool cleanTransactionsOnly,
        bool cleanAllOperationalData,
        bool cleanOrphanedAttachments,
        bool createSafetyBackup,
        string backupDirectory,
        CancellationToken cancellationToken = default)
    {
        if (!cleanTransactionsOnly && !cleanAllOperationalData && !cleanOrphanedAttachments)
        {
            throw new AppValidationException("Select at least one cleanup activity to execute.");
        }

        string? safetyBackupPath = null;
        if (createSafetyBackup && (cleanTransactionsOnly || cleanAllOperationalData))
        {
            var backup = await CreateBackupAsync(backupDirectory, cancellationToken);
            safetyBackupPath = backup.FullPath;
        }

        var result = new CleanupResult
        {
            SafetyBackupPath = safetyBackupPath
        };

        if (cleanAllOperationalData)
        {
            var dbResult = await _maintenanceRepository.CleanAllOperationalDataAsync(cancellationToken);
            result.DeletedReceipts = dbResult.DeletedReceipts;
            result.DeletedLoans = dbResult.DeletedLoans;
            result.DeletedCustomers = dbResult.DeletedCustomers;
            result.DeletedNominees = dbResult.DeletedNominees;
            result.DeletedLedgerAccounts = dbResult.DeletedLedgerAccounts;
        }
        else if (cleanTransactionsOnly)
        {
            var dbResult = await _maintenanceRepository.CleanTransactionsAsync(cancellationToken);
            result.DeletedReceipts = dbResult.DeletedReceipts;
            result.DeletedLoans = dbResult.DeletedLoans;
        }

        if (cleanOrphanedAttachments)
        {
            var referenced = await _maintenanceRepository.GetReferencedAttachmentPathsAsync(cancellationToken);
            result.DeletedOrphanedFiles = _attachmentStorageService.DeleteOrphanedAttachments(referenced);
        }

        return result;
    }
}

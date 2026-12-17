using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Wpf.Services;

namespace LoanManagement.Wpf.ViewModels;

public partial class MaintenanceViewModel : ObservableObject, IModuleViewModel
{
    private readonly MaintenanceService _maintenanceService;
    private readonly IDialogService _dialogService;

    public string Title => "Backup & Cleanup";

    public ObservableCollection<BackupFileInfo> Backups { get; } = [];

    [ObservableProperty]
    private BackupFileInfo? _selectedBackup;

    [ObservableProperty]
    private string _backupDirectory;

    [ObservableProperty]
    private bool _cleanTransactionsOnly;

    [ObservableProperty]
    private bool _cleanAllOperationalData;

    [ObservableProperty]
    private bool _cleanOrphanedAttachments = true;

    [ObservableProperty]
    private bool _createSafetyBackup = true;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _activityLog = string.Empty;

    public MaintenanceViewModel(MaintenanceService maintenanceService, IDialogService dialogService)
    {
        _maintenanceService = maintenanceService;
        _dialogService = dialogService;
        _backupDirectory = maintenanceService.DefaultBackupDirectory;
    }

    public Task LoadAsync()
    {
        RefreshBackups();
        return Task.CompletedTask;
    }

    partial void OnCleanAllOperationalDataChanged(bool value)
    {
        if (value)
        {
            CleanTransactionsOnly = false;
        }
    }

    partial void OnCleanTransactionsOnlyChanged(bool value)
    {
        if (value)
        {
            CleanAllOperationalData = false;
        }
    }

    private void RefreshBackups()
    {
        var list = _maintenanceService.ListBackups(BackupDirectory);
        Backups.Clear();
        foreach (var item in list)
        {
            Backups.Add(item);
        }
    }

    [RelayCommand]
    private void BrowseBackupFolder()
    {
        var folder = _dialogService.BrowseFolder(BackupDirectory);
        if (!string.IsNullOrWhiteSpace(folder))
        {
            BackupDirectory = folder;
            RefreshBackups();
        }
    }

    [RelayCommand]
    private void OpenBackupFolder()
    {
        try
        {
            _maintenanceService.OpenBackupFolder(BackupDirectory);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to open backup folder: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task CreateBackupAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var backup = await _maintenanceService.CreateBackupAsync(BackupDirectory);
            RefreshBackups();
            AppendLog($"Backup created: {backup.FileName} ({backup.SizeDisplay})");
            _dialogService.ShowInfo($"Database backup created:\n{backup.FullPath}");
        }
        catch (Exception ex)
        {
            AppendLog($"Backup failed: {ex.Message}");
            _dialogService.ShowError($"Backup failed: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void DeleteSelectedBackup()
    {
        if (SelectedBackup is null)
        {
            _dialogService.ShowError("Please select a backup file to delete.");
            return;
        }

        if (!_dialogService.Confirm($"Delete backup file '{SelectedBackup.FileName}'?"))
        {
            return;
        }

        try
        {
            var name = SelectedBackup.FileName;
            _maintenanceService.DeleteBackup(SelectedBackup.FullPath);
            RefreshBackups();
            AppendLog($"Deleted backup: {name}");
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to delete backup: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task ExecuteCleanupAsync()
    {
        if (IsBusy) return;

        if (!CleanTransactionsOnly && !CleanAllOperationalData && !CleanOrphanedAttachments)
        {
            _dialogService.ShowError("Select at least one cleanup activity to execute.");
            return;
        }

        var warning = CleanAllOperationalData
            ? "This will permanently delete ALL Loans, Receipts, Customers, Nominees, and Ledger Accounts (Plans & Ledger Groups will be kept). Continue?"
            : CleanTransactionsOnly
                ? "This will permanently delete ALL Loans, Installments, and Receipts. Continue?"
                : "This will remove orphaned attachment files not referenced by any Customer or Nominee. Continue?";

        if (!_dialogService.Confirm(warning, "Confirm Clean Activity"))
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _maintenanceService.ExecuteCleanupAsync(
                CleanTransactionsOnly,
                CleanAllOperationalData,
                CleanOrphanedAttachments,
                CreateSafetyBackup,
                BackupDirectory);

            RefreshBackups();

            if (!string.IsNullOrWhiteSpace(result.SafetyBackupPath))
            {
                AppendLog($"Safety backup saved: {result.SafetyBackupPath}");
            }

            if (CleanAllOperationalData)
            {
                AppendLog($"Cleaned operational data — Receipts: {result.DeletedReceipts}, Loans: {result.DeletedLoans}, Customers: {result.DeletedCustomers}, Nominees: {result.DeletedNominees}, Ledger Accounts: {result.DeletedLedgerAccounts}.");
            }
            else if (CleanTransactionsOnly)
            {
                AppendLog($"Cleaned transactions — Receipts: {result.DeletedReceipts}, Loans: {result.DeletedLoans}.");
            }

            if (CleanOrphanedAttachments)
            {
                AppendLog($"Cleaned orphaned attachments — Files removed: {result.DeletedOrphanedFiles}.");
            }

            _dialogService.ShowInfo("Clean activity completed successfully.");
        }
        catch (Exception ex)
        {
            AppendLog($"Clean activity failed: {ex.Message}");
            _dialogService.ShowError($"Clean activity failed: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void AppendLog(string message)
    {
        var entry = $"[{DateTime.Now:dd-MM-yyyy HH:mm:ss}] {message}";
        ActivityLog = string.IsNullOrEmpty(ActivityLog)
            ? entry
            : $"{entry}{Environment.NewLine}{ActivityLog}";
    }
}

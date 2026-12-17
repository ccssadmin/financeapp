namespace LoanManagement.Domain.Entities;

public sealed class BackupFileInfo
{
    public string FileName { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }

    public string SizeDisplay => SizeBytes >= 1024 * 1024
        ? $"{SizeBytes / (1024d * 1024d):N2} MB"
        : $"{Math.Max(1, SizeBytes / 1024d):N0} KB";
}

public sealed class CleanupResult
{
    public int DeletedReceipts { get; set; }
    public int DeletedLoans { get; set; }
    public int DeletedCustomers { get; set; }
    public int DeletedNominees { get; set; }
    public int DeletedLedgerAccounts { get; set; }
    public int DeletedOrphanedFiles { get; set; }
    public string? SafetyBackupPath { get; set; }
}

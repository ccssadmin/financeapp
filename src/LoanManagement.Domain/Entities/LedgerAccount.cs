namespace LoanManagement.Domain.Entities;

public sealed class LedgerAccount
{
    public long Id { get; set; }
    public string AccountName { get; set; } = string.Empty;
    public long? LedgerMasterId { get; set; }
    public string LedgerMasterName { get; set; } = string.Empty;
    public long LedgerGroupId { get; set; }
    public string LedgerGroupName { get; set; } = string.Empty;
    public decimal OpeningBalance { get; set; }
    public DateOnly? OpeningDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

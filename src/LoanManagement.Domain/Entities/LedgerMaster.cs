namespace LoanManagement.Domain.Entities;

public sealed class LedgerMaster
{
    public long Id { get; set; }
    public string MasterCode { get; set; } = string.Empty;
    public string MasterName { get; set; } = string.Empty;
    public long LedgerGroupId { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

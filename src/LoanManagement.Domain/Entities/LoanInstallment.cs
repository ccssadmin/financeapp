namespace LoanManagement.Domain.Entities;

public sealed class LoanInstallment
{
    public long Id { get; set; }
    public long LoanId { get; set; }
    public int InstallmentNo { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal DueAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal LateFeePaid { get; set; }
    public string Status { get; set; } = "PENDING";
    public DateOnly? PaidDate { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public decimal PendingAmount => Math.Max(0m, DueAmount - PaidAmount);
}

namespace LoanManagement.Domain.Entities;

public sealed class LoanPaymentSummary
{
    public long LoanId { get; set; }
    public string LoanNo { get; set; } = string.Empty;
    public long CustomerId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public DateOnly LoanDate { get; set; }
    public DateOnly FirstDueDate { get; set; }
    public decimal LoanAmount { get; set; }
    public decimal Deduction { get; set; }
    public decimal DocCharges { get; set; }
    public decimal CashHandover { get; set; }
    public int Duration { get; set; }
    public decimal InstallmentAmount { get; set; }
    public decimal TotalDueAmount { get; set; }
    public decimal TotalPaidAmount { get; set; }
    public decimal PendingAmount { get; set; }
    public decimal TotalLateFeePaid { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public string Status { get; set; } = "ACTIVE";
}

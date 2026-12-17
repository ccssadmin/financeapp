namespace LoanManagement.Domain.Entities;

public sealed class Loan
{
    public long Id { get; set; }
    public string LoanNo { get; set; } = string.Empty;
    public long CustomerId { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerMobile { get; set; }
    public long PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public DateOnly LoanDate { get; set; }
    public DateOnly FirstDueDate { get; set; }
    public decimal LoanAmount { get; set; }
    public decimal Deduction { get; set; }
    public decimal DocCharges { get; set; }
    public decimal CashHandover { get; set; }
    public int Duration { get; set; }
    public decimal InstallmentAmount { get; set; }
    public string HandoverMode { get; set; } = "CASH";
    public long? HandoverLedgerAccountId { get; set; }
    public decimal HandoverCashAmount { get; set; }
    public decimal HandoverGpayAmount { get; set; }
    public string? Remarks { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

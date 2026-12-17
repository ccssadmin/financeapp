namespace LoanManagement.Domain.Entities;

public sealed class CollectionReportRow
{
    public string ReceiptNo { get; set; } = string.Empty;
    public DateOnly PaymentDate { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string LoanNo { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public string PaymentMode { get; set; } = string.Empty;
    public decimal CashAmount { get; set; }
    public decimal GpayAmount { get; set; }
    public decimal BankAmount { get; set; }
    public decimal InstallmentPaidAmount { get; set; }
    public decimal LateFee { get; set; }
    public decimal TotalAmount { get; set; }
}

public sealed class LoanDisbursementReportRow
{
    public string LoanNo { get; set; } = string.Empty;
    public DateOnly LoanDate { get; set; }
    public DateOnly FirstDueDate { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public decimal LoanAmount { get; set; }
    public decimal Deduction { get; set; }
    public decimal DocCharges { get; set; }
    public decimal CashHandover { get; set; }
    public string HandoverMode { get; set; } = string.Empty;
    public decimal HandoverCashAmount { get; set; }
    public decimal HandoverGpayAmount { get; set; }
    public string Status { get; set; } = string.Empty;
}

public sealed class PendingInstallmentReportRow
{
    public string LoanNo { get; set; } = string.Empty;
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerMobile { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public int InstallmentNo { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal DueAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal PendingAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public int DaysOverdue { get; set; }
}

public sealed class CustomerOutstandingReportRow
{
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerMobile { get; set; }
    public string LoanNo { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public DateOnly LoanDate { get; set; }
    public decimal LoanAmount { get; set; }
    public decimal TotalPaidAmount { get; set; }
    public decimal PendingAmount { get; set; }
    public decimal TotalLateFeePaid { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public string Status { get; set; } = string.Empty;
}

public sealed class DayBookRow
{
    public DateOnly Date { get; set; }
    public string FromAccount { get; set; } = string.Empty;
    public string ToAccount { get; set; } = string.Empty;
    public string LoanNo { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
}

public sealed class DayBookReportResult
{
    public decimal OpeningBalance { get; init; }
    public IReadOnlyList<DayBookRow> Rows { get; init; } = [];
    public decimal TotalDebit { get; init; }
    public decimal TotalCredit { get; init; }
    public decimal ClosingBalance { get; init; }
}

namespace LoanManagement.Domain.Entities;

public sealed class Receipt
{
    public long Id { get; set; }
    public string ReceiptNo { get; set; } = string.Empty;
    public long LoanId { get; set; }
    public long CustomerId { get; set; }
    public DateOnly PaymentDate { get; set; }
    public string PaymentMode { get; set; } = "CASH";
    public decimal CashAmount { get; set; }
    public decimal GpayAmount { get; set; }
    public decimal BankAmount { get; set; }
    public decimal InstallmentPaidAmount { get; set; }
    public decimal LateFee { get; set; }
    public decimal TotalAmount { get; set; }
    public string ReceiptCustomerId { get; set; } = string.Empty;
    public string ReceiptCustomerName { get; set; } = string.Empty;
    public string? ReceiptCustomerMobile { get; set; }
    public string ReceiptCustomerAddress { get; set; } = string.Empty;
    public string ReceiptLoanNo { get; set; } = string.Empty;
    public string ReceiptPlanName { get; set; } = string.Empty;
    public decimal ReceiptLoanAmount { get; set; }
    public decimal PreviousPaidAmount { get; set; }
    public decimal BalanceAfterPayment { get; set; }
    public string? Remarks { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

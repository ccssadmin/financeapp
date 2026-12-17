namespace LoanManagement.Domain.Entities;

public sealed class DashboardSummary
{
    public int TotalCustomers { get; init; }
    public int TotalNominees { get; init; }
    public int ActiveLoansCount { get; init; }
    public int ClosedLoansCount { get; init; }
    public int TotalLoansCount => ActiveLoansCount + ClosedLoansCount;

    public decimal TotalLoanDisbursed { get; init; }
    public decimal TotalCashHandover { get; init; }
    public decimal TotalCollected { get; init; }
    public decimal TotalLateFeeCollected { get; init; }
    public decimal TotalPending { get; init; }

    public decimal TodayCollection { get; init; }
    public int TodayReceiptsCount { get; init; }
    public decimal TodayDisbursed { get; init; }

    public int OverdueInstallmentsCount { get; init; }
    public decimal OverdueAmount { get; init; }

    public IReadOnlyList<PlanBreakdownItem> PlanBreakdowns { get; init; } = [];
    public IReadOnlyList<ModeBreakdownItem> ModeBreakdowns { get; init; } = [];
    public IReadOnlyList<DailyCollectionPoint> DailyCollections { get; init; } = [];
    public IReadOnlyList<RecentReceiptItem> RecentReceipts { get; init; } = [];
    public IReadOnlyList<UpcomingDueItem> UpcomingDues { get; init; } = [];
}

public sealed class PlanBreakdownItem
{
    public string PlanName { get; init; } = string.Empty;
    public int LoanCount { get; init; }
    public decimal TotalLoanAmount { get; init; }
    public decimal TotalCollected { get; init; }
    public decimal TotalPending { get; init; }
    public double BarWidth { get; set; }
}

public sealed class ModeBreakdownItem
{
    public string ModeName { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public double Percentage { get; set; }
    public double BarWidth { get; set; }
}

public sealed class DailyCollectionPoint
{
    public DateOnly Date { get; init; }
    public string DateLabel => Date.ToString("dd-MMM");
    public decimal Amount { get; init; }
    public double BarHeight { get; set; }
}

public sealed class RecentReceiptItem
{
    public string ReceiptNo { get; init; } = string.Empty;
    public DateOnly PaymentDate { get; init; }
    public string LoanNo { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string PaymentMode { get; init; } = string.Empty;
    public decimal TotalPaid { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
}

public sealed class UpcomingDueItem
{
    public string LoanNo { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string? Mobile1 { get; init; }
    public int InstallmentNo { get; init; }
    public DateOnly DueDate { get; init; }
    public decimal PendingAmount { get; init; }
    public string Status { get; init; } = string.Empty;
}

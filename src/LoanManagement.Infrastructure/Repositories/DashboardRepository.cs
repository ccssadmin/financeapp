using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class DashboardRepository : IDashboardRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DashboardRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<DashboardSummary> GetSummaryAsync(DateOnly asOfDate, CancellationToken cancellationToken = default)
    {
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        const string kpiSql = """
            SELECT
                (SELECT COUNT(*)::int FROM customers) AS total_customers,
                (SELECT COUNT(*)::int FROM nominees) AS total_nominees,
                (SELECT COUNT(*)::int FROM loans WHERE status = 'ACTIVE') AS active_loans_count,
                (SELECT COUNT(*)::int FROM loans WHERE status = 'CLOSED') AS closed_loans_count,
                COALESCE((SELECT SUM(loan_amount) FROM loans), 0) AS total_loan_disbursed,
                COALESCE((SELECT SUM(cash_handover) FROM loans), 0) AS total_cash_handover,
                COALESCE((SELECT SUM(total_amount) FROM receipts), 0) AS total_collected,
                COALESCE((SELECT SUM(late_fee) FROM receipts), 0) AS total_late_fee_collected,
                COALESCE((SELECT SUM(GREATEST(due_amount - paid_amount, 0)) FROM loan_installments), 0) AS total_pending,
                COALESCE((SELECT SUM(total_amount) FROM receipts WHERE payment_date = @AsOfDate), 0) AS today_collection,
                (SELECT COUNT(*)::int FROM receipts WHERE payment_date = @AsOfDate) AS today_receipts_count,
                COALESCE((SELECT SUM(loan_amount) FROM loans WHERE loan_date = @AsOfDate), 0) AS today_disbursed,
                (SELECT COUNT(*)::int FROM loan_installments WHERE due_date < @AsOfDate AND status <> 'PAID') AS overdue_installments_count,
                COALESCE((SELECT SUM(GREATEST(due_amount - paid_amount, 0)) FROM loan_installments WHERE due_date < @AsOfDate AND status <> 'PAID'), 0) AS overdue_amount;
            """;

        var kpi = await conn.QuerySingleAsync<DashboardKpiRow>(
            new CommandDefinition(kpiSql, new { AsOfDate = asOfDate }, cancellationToken: cancellationToken));

        const string planSql = """
            SELECT
                p.name AS plan_name,
                COUNT(l.id)::int AS loan_count,
                COALESCE(SUM(l.loan_amount), 0) AS total_loan_amount,
                COALESCE(SUM(inst.paid_sum), 0) AS total_collected,
                COALESCE(SUM(inst.pending_sum), 0) AS total_pending
            FROM plans p
            LEFT JOIN loans l ON l.plan_id = p.id
            LEFT JOIN LATERAL (
                SELECT
                    COALESCE(SUM(li.paid_amount), 0) AS paid_sum,
                    COALESCE(SUM(GREATEST(li.due_amount - li.paid_amount, 0)), 0) AS pending_sum
                FROM loan_installments li
                WHERE li.loan_id = l.id
            ) inst ON TRUE
            GROUP BY p.id, p.name
            ORDER BY total_loan_amount DESC, p.name;
            """;

        var plans = (await conn.QueryAsync<PlanBreakdownItem>(
            new CommandDefinition(planSql, cancellationToken: cancellationToken))).ToList();

        const string modeSql = """
            SELECT
                payment_mode AS mode_name,
                COALESCE(SUM(total_amount), 0) AS amount
            FROM receipts
            GROUP BY payment_mode
            ORDER BY amount DESC, payment_mode;
            """;

        var modes = (await conn.QueryAsync<ModeBreakdownItem>(
            new CommandDefinition(modeSql, cancellationToken: cancellationToken))).ToList();

        var fromDate = asOfDate.AddDays(-13);
        const string dailySql = """
            SELECT
                gs::date AS date,
                COALESCE(SUM(r.total_amount), 0) AS amount
            FROM generate_series(@FromDate::date, @AsOfDate::date, interval '1 day') AS gs
            LEFT JOIN receipts r ON r.payment_date = gs::date
            GROUP BY gs::date
            ORDER BY gs::date;
            """;

        var daily = (await conn.QueryAsync<DailyCollectionPoint>(
            new CommandDefinition(dailySql, new { FromDate = fromDate, AsOfDate = asOfDate }, cancellationToken: cancellationToken))).ToList();

        const string recentSql = """
            SELECT
                r.receipt_no,
                r.payment_date,
                l.loan_no,
                c.name AS customer_name,
                r.payment_mode,
                r.total_amount AS total_paid,
                r.created_by
            FROM receipts r
            INNER JOIN loans l ON l.id = r.loan_id
            INNER JOIN customers c ON c.id = l.customer_id
            ORDER BY r.payment_date DESC, r.id DESC
            LIMIT 10;
            """;

        var recent = (await conn.QueryAsync<RecentReceiptItem>(
            new CommandDefinition(recentSql, cancellationToken: cancellationToken))).ToList();

        const string duesSql = """
            SELECT
                l.loan_no,
                c.name AS customer_name,
                c.mobile_1,
                li.installment_no,
                li.due_date,
                GREATEST(li.due_amount - li.paid_amount, 0) AS pending_amount,
                CASE WHEN li.due_date < @AsOfDate THEN 'OVERDUE' ELSE 'DUE' END AS status
            FROM loan_installments li
            INNER JOIN loans l ON l.id = li.loan_id
            INNER JOIN customers c ON c.id = l.customer_id
            WHERE li.status <> 'PAID'
              AND li.due_date <= @DueHorizon
            ORDER BY li.due_date ASC, l.loan_no ASC
            LIMIT 12;
            """;

        var dues = (await conn.QueryAsync<UpcomingDueItem>(
            new CommandDefinition(duesSql, new { AsOfDate = asOfDate, DueHorizon = asOfDate.AddDays(3) }, cancellationToken: cancellationToken))).ToList();

        return new DashboardSummary
        {
            TotalCustomers = kpi.TotalCustomers,
            TotalNominees = kpi.TotalNominees,
            ActiveLoansCount = kpi.ActiveLoansCount,
            ClosedLoansCount = kpi.ClosedLoansCount,
            TotalLoanDisbursed = kpi.TotalLoanDisbursed,
            TotalCashHandover = kpi.TotalCashHandover,
            TotalCollected = kpi.TotalCollected,
            TotalLateFeeCollected = kpi.TotalLateFeeCollected,
            TotalPending = kpi.TotalPending,
            TodayCollection = kpi.TodayCollection,
            TodayReceiptsCount = kpi.TodayReceiptsCount,
            TodayDisbursed = kpi.TodayDisbursed,
            OverdueInstallmentsCount = kpi.OverdueInstallmentsCount,
            OverdueAmount = kpi.OverdueAmount,
            PlanBreakdowns = plans,
            ModeBreakdowns = modes,
            DailyCollections = daily,
            RecentReceipts = recent,
            UpcomingDues = dues
        };
    }

    private sealed class DashboardKpiRow
    {
        public int TotalCustomers { get; init; }
        public int TotalNominees { get; init; }
        public int ActiveLoansCount { get; init; }
        public int ClosedLoansCount { get; init; }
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
    }
}

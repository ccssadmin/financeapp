using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class ReportRepository : IReportRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ReportRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<CollectionReportRow>> GetCollectionsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        string? paymentMode,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT receipt_no,
                   payment_date,
                   receipt_customer_id AS customer_code,
                   receipt_customer_name AS customer_name,
                   receipt_loan_no AS loan_no,
                   receipt_plan_name AS plan_name,
                   payment_mode,
                   cash_amount,
                   gpay_amount,
                   bank_amount,
                   installment_paid_amount,
                   late_fee,
                   total_amount
            FROM receipts
            WHERE payment_date BETWEEN @FromDate AND @ToDate
              AND (@PaymentMode IS NULL OR LOWER(payment_mode) = LOWER(@PaymentMode))
            ORDER BY payment_date DESC, id DESC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<CollectionReportRow>(
            new CommandDefinition(sql, new { FromDate = fromDate, ToDate = toDate, PaymentMode = paymentMode }, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<LoanDisbursementReportRow>> GetDisbursementsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT l.loan_no,
                   l.loan_date,
                   l.first_due_date,
                   c.customer_id AS customer_code,
                   c.name AS customer_name,
                   l.plan_name,
                   l.loan_amount,
                   l.deduction,
                   l.doc_charges,
                   l.cash_handover,
                   l.handover_mode,
                   l.handover_cash_amount,
                   l.handover_gpay_amount,
                   l.status
            FROM loans l
            INNER JOIN customers c ON c.id = l.customer_id
            WHERE l.loan_date BETWEEN @FromDate AND @ToDate
            ORDER BY l.loan_date DESC, l.id DESC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<LoanDisbursementReportRow>(
            new CommandDefinition(sql, new { FromDate = fromDate, ToDate = toDate }, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<PendingInstallmentReportRow>> GetPendingInstallmentsAsync(
        DateOnly asOfDate,
        bool overdueOnly,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT l.loan_no,
                   c.customer_id AS customer_code,
                   c.name AS customer_name,
                   COALESCE(c.mobile_1, c.mobile_2) AS customer_mobile,
                   l.plan_name,
                   li.installment_no,
                   li.due_date,
                   li.due_amount,
                   li.paid_amount,
                   (li.due_amount - li.paid_amount) AS pending_amount,
                   li.status,
                   GREATEST(0, (@AsOfDate::date - li.due_date))::int AS days_overdue
            FROM loan_installments li
            INNER JOIN loans l ON l.id = li.loan_id
            INNER JOIN customers c ON c.id = l.customer_id
            WHERE li.status <> 'PAID'
              AND (NOT @OverdueOnly OR li.due_date < @AsOfDate)
            ORDER BY li.due_date ASC, l.loan_no ASC, li.installment_no ASC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<PendingInstallmentReportRow>(
            new CommandDefinition(sql, new { AsOfDate = asOfDate, OverdueOnly = overdueOnly }, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<CustomerOutstandingReportRow>> GetCustomerOutstandingAsync(
        string? searchText,
        CancellationToken cancellationToken = default)
    {
        var (whereClause, parameters) = SqlSearchHelper.BuildTokenFilter(
            searchText,
            "c.customer_id",
            "c.name",
            "c.mobile_1",
            "c.mobile_2",
            "l.loan_no",
            "l.plan_name");

        var sql = $"""
            SELECT c.customer_id AS customer_code,
                   c.name AS customer_name,
                   COALESCE(c.mobile_1, c.mobile_2) AS customer_mobile,
                   l.loan_no,
                   l.plan_name,
                   l.loan_date,
                   l.loan_amount,
                   COALESCE(SUM(li.paid_amount), 0.00) AS total_paid_amount,
                   COALESCE(SUM(li.due_amount - li.paid_amount), 0.00) AS pending_amount,
                   COALESCE(SUM(li.late_fee_paid), 0.00) AS total_late_fee_paid,
                   MIN(CASE WHEN li.status <> 'PAID' THEN li.due_date END) AS next_due_date,
                   l.status
            FROM loans l
            INNER JOIN customers c ON c.id = l.customer_id
            LEFT JOIN loan_installments li ON li.loan_id = l.id
            {whereClause}
            GROUP BY c.customer_id, c.name, c.mobile_1, c.mobile_2, l.id, l.loan_no, l.plan_name, l.loan_date, l.loan_amount, l.status
            ORDER BY l.id DESC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<CustomerOutstandingReportRow>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<DayBookReportResult> GetDayBookAsync(
        DateOnly fromDate,
        DateOnly toDate,
        long? ledgerGroupId,
        long? ledgerAccountId,
        CancellationToken cancellationToken = default)
    {
        const string openingSql = """
            SELECT COALESCE(SUM(la.opening_balance), 0.00)
            FROM ledger_account la
            WHERE la.is_active = TRUE
              AND (@LedgerGroupId IS NULL OR la.ledger_group_id = @LedgerGroupId)
              AND (@LedgerAccountId IS NULL OR la.id = @LedgerAccountId);
            """;

        const string rowsSql = """
            SELECT lt.transaction_date AS date,
                   COALESCE(lt.from_account_name, lt.ledger_account_name, '') AS from_account,
                   COALESCE(lt.to_account_name, '') AS to_account,
                   COALESCE(l.loan_no, '') AS loan_no,
                   COALESCE(c.name, '') AS customer_name,
                   COALESCE(lt.narration, '') AS description,
                   lt.debit_amount,
                   lt.credit_amount
            FROM ledger_transactions lt
            LEFT JOIN loans l ON l.id = lt.loan_id
            LEFT JOIN customers c ON c.id = lt.customer_id
            LEFT JOIN ledger_account la ON la.id = lt.ledger_account_id
            WHERE lt.transaction_date BETWEEN @FromDate AND @ToDate
              AND (
                    @LedgerGroupId IS NULL
                    OR la.ledger_group_id = @LedgerGroupId
                    OR EXISTS (
                        SELECT 1 FROM ledger_account la2
                        WHERE la2.ledger_group_id = @LedgerGroupId
                          AND (
                                LOWER(la2.account_name) = LOWER(COALESCE(lt.from_account_name, ''))
                             OR LOWER(la2.account_name) = LOWER(COALESCE(lt.to_account_name, ''))
                             OR (lt.customer_id IS NOT NULL AND LOWER(la2.account_name) = LOWER(c.customer_id || ' - ' || c.name))
                          )
                    )
              )
              AND (
                    @LedgerAccountId IS NULL
                    OR lt.ledger_account_id = @LedgerAccountId
                    OR EXISTS (
                        SELECT 1 FROM ledger_account la3
                        WHERE la3.id = @LedgerAccountId
                          AND (
                                LOWER(la3.account_name) = LOWER(COALESCE(lt.from_account_name, ''))
                             OR LOWER(la3.account_name) = LOWER(COALESCE(lt.to_account_name, ''))
                             OR (lt.customer_id IS NOT NULL AND LOWER(la3.account_name) = LOWER(c.customer_id || ' - ' || c.name))
                          )
                    )
              )
            ORDER BY lt.transaction_date ASC, lt.id ASC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var openingBalance = await conn.ExecuteScalarAsync<decimal>(
            new CommandDefinition(openingSql, new { LedgerGroupId = ledgerGroupId, LedgerAccountId = ledgerAccountId }, cancellationToken: cancellationToken));

        var rows = (await conn.QueryAsync<DayBookRow>(
            new CommandDefinition(
                rowsSql,
                new { FromDate = fromDate, ToDate = toDate, LedgerGroupId = ledgerGroupId, LedgerAccountId = ledgerAccountId },
                cancellationToken: cancellationToken))).ToList();

        var totalDebit = rows.Sum(r => r.DebitAmount);
        var totalCredit = rows.Sum(r => r.CreditAmount);
        var closingBalance = openingBalance + totalCredit - totalDebit;

        return new DayBookReportResult
        {
            OpeningBalance = openingBalance,
            Rows = rows,
            TotalDebit = totalDebit,
            TotalCredit = totalCredit,
            ClosingBalance = closingBalance
        };
    }
}

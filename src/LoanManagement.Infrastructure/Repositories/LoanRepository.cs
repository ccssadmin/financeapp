using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;
using LoanManagement.Domain.Services;
using LoanManagement.Infrastructure.Data;
using Npgsql;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class LoanRepository : ILoanRepository
{
    private readonly NpgsqlConnectionFactory _connectionFactory;
    private readonly ICurrentUserService? _currentUserService;

    public LoanRepository(NpgsqlConnectionFactory connectionFactory, ICurrentUserService? currentUserService = null)
    {
        _connectionFactory = connectionFactory;
        _currentUserService = currentUserService;
    }

    private string Actor => _currentUserService?.CurrentUsername ?? "SYSTEM";

    public async Task<IReadOnlyList<Loan>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        var (whereClause, parameters) = SqlSearchHelper.BuildTokenFilter(
            searchText,
            "l.loan_no",
            "c.customer_id",
            "c.name",
            "c.mobile_1",
            "c.mobile_2",
            "l.plan_name");

        var sql = $"""
            SELECT l.id, l.loan_no, l.customer_id, c.customer_id AS customer_code, c.name AS customer_name,
                   COALESCE(c.mobile_1, c.mobile_2) AS customer_mobile,
                   l.plan_id, l.plan_name, l.loan_date, l.first_due_date,
                   l.loan_amount, l.deduction, l.doc_charges, l.cash_handover,
                   l.duration, l.installment_amount, l.handover_mode, l.handover_ledger_account_id,
                   l.handover_cash_amount, l.handover_gpay_amount, l.remarks, l.status,
                   l.created_at, l.updated_at
            FROM loans l
            INNER JOIN customers c ON c.id = l.customer_id
            {whereClause}
            ORDER BY l.id DESC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<Loan>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<Loan?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT l.id, l.loan_no, l.customer_id, c.customer_id AS customer_code, c.name AS customer_name,
                   COALESCE(c.mobile_1, c.mobile_2) AS customer_mobile,
                   l.plan_id, l.plan_name, l.loan_date, l.first_due_date,
                   l.loan_amount, l.deduction, l.doc_charges, l.cash_handover,
                   l.duration, l.installment_amount, l.handover_mode, l.handover_ledger_account_id,
                   l.handover_cash_amount, l.handover_gpay_amount, l.remarks, l.status,
                   l.created_at, l.updated_at
            FROM loans l
            INNER JOIN customers c ON c.id = l.customer_id
            WHERE l.id = @Id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<Loan>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<LoanInstallment>> GetInstallmentsByLoanIdAsync(long loanId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, loan_id, installment_no, due_date, due_amount, paid_amount, late_fee_paid, status, paid_date, created_at, updated_at
            FROM loan_installments
            WHERE loan_id = @LoanId
            ORDER BY installment_no ASC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<LoanInstallment>(
            new CommandDefinition(sql, new { LoanId = loanId }, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<LoanPaymentSummary>> GetCustomerLoanSummariesAsync(long customerId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT l.id AS loan_id,
                   l.loan_no,
                   l.customer_id,
                   l.plan_name,
                   l.loan_date,
                   l.first_due_date,
                   l.loan_amount,
                   l.deduction,
                   l.doc_charges,
                   l.cash_handover,
                   l.duration,
                   l.installment_amount,
                   COALESCE(SUM(li.due_amount), 0.00) AS total_due_amount,
                   COALESCE(SUM(li.paid_amount), 0.00) AS total_paid_amount,
                   COALESCE(SUM(li.due_amount - li.paid_amount), 0.00) AS pending_amount,
                   COALESCE(SUM(li.late_fee_paid), 0.00) AS total_late_fee_paid,
                   MIN(CASE WHEN li.status <> 'PAID' THEN li.due_date END) AS next_due_date,
                   l.status
            FROM loans l
            LEFT JOIN loan_installments li ON li.loan_id = l.id
            WHERE l.customer_id = @CustomerId
            GROUP BY l.id
            ORDER BY l.id DESC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<LoanPaymentSummary>(
            new CommandDefinition(sql, new { CustomerId = customerId }, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<string> GetNextLoanNoAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT loan_no FROM loans;";
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var existing = await conn.QueryAsync<string>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return CustomerIdFormatter.FormatNextLoanNo(existing);
    }

    public async Task<Loan> CreateWithScheduleAsync(
        Loan loan,
        IReadOnlyList<LoanInstallment> schedule,
        CancellationToken cancellationToken = default)
    {
        const string insertLoanSql = """
            INSERT INTO loans (
                loan_no, customer_id, plan_id, plan_name, loan_date, first_due_date,
                loan_amount, deduction, doc_charges, cash_handover, duration, installment_amount,
                handover_mode, handover_ledger_account_id, handover_cash_amount, handover_gpay_amount, remarks, status,
                created_by, updated_by)
            VALUES (
                @LoanNo, @CustomerId, @PlanId, @PlanName, @LoanDate, @FirstDueDate,
                @LoanAmount, @Deduction, @DocCharges, @CashHandover, @Duration, @InstallmentAmount,
                @HandoverMode, @HandoverLedgerAccountId, @HandoverCashAmount, @HandoverGpayAmount, @Remarks, @Status,
                @Actor, @Actor)
            RETURNING id;
            """;

        const string insertInstallmentSql = """
            INSERT INTO loan_installments (
                loan_id, installment_no, due_date, due_amount, paid_amount, late_fee_paid, status, paid_date, created_by, updated_by)
            VALUES (
                @LoanId, @InstallmentNo, @DueDate, @DueAmount, @PaidAmount, @LateFeePaid, @Status, @PaidDate, @Actor, @Actor);
            """;

        const string insertLedgerTxSql = """
            INSERT INTO ledger_transactions (
                transaction_date, voucher_type, voucher_no, loan_id, customer_id,
                ledger_account_id, ledger_account_name, from_account_name, to_account_name,
                entry_type, debit_amount, credit_amount, narration, created_by, updated_by)
            VALUES (
                @TransactionDate, 'LOAN_DISBURSEMENT', @VoucherNo, @LoanId, @CustomerId,
                @LedgerAccountId, @LedgerAccountName, @FromAccountName, @ToAccountName,
                @EntryType, @DebitAmount, @CreditAmount, @Narration, @Actor, @Actor);
            """;

        await using var conn = await _connectionFactory.CreateOpenNpgsqlConnectionAsync(cancellationToken);
        await using var tx = await conn.BeginTransactionAsync(cancellationToken);

        try
        {
            var actor = Actor;
            var loanId = await conn.ExecuteScalarAsync<long>(
                new CommandDefinition(insertLoanSql, new
                {
                    loan.LoanNo,
                    loan.CustomerId,
                    loan.PlanId,
                    loan.PlanName,
                    loan.LoanDate,
                    loan.FirstDueDate,
                    loan.LoanAmount,
                    loan.Deduction,
                    loan.DocCharges,
                    loan.CashHandover,
                    loan.Duration,
                    loan.InstallmentAmount,
                    loan.HandoverMode,
                    loan.HandoverLedgerAccountId,
                    loan.HandoverCashAmount,
                    loan.HandoverGpayAmount,
                    loan.Remarks,
                    loan.Status,
                    Actor = actor
                }, transaction: tx, cancellationToken: cancellationToken));

            var installmentParams = schedule.Select(item =>
            {
                item.LoanId = loanId;
                return new
                {
                    item.LoanId,
                    item.InstallmentNo,
                    item.DueDate,
                    item.DueAmount,
                    item.PaidAmount,
                    item.LateFeePaid,
                    item.Status,
                    item.PaidDate,
                    Actor = actor
                };
            }).ToList();

            await conn.ExecuteAsync(
                new CommandDefinition(insertInstallmentSql, installmentParams, transaction: tx, cancellationToken: cancellationToken));

            var handoverAccountId = loan.HandoverLedgerAccountId ?? await conn.ExecuteScalarAsync<long?>(
                new CommandDefinition(
                    "SELECT id FROM ledger_account WHERE LOWER(account_name) = LOWER(@Name) LIMIT 1;",
                    new { Name = loan.HandoverMode },
                    transaction: tx,
                    cancellationToken: cancellationToken));

            var baseNarration = $"Loan {loan.LoanNo} Cash Handover ({loan.PlanName} - Loan: {loan.LoanAmount:N2}, Deduction: {loan.Deduction:N2}, Doc: {loan.DocCharges:N2})";
            var narration = string.IsNullOrWhiteSpace(loan.Remarks)
                ? baseNarration
                : $"{baseNarration} | Ref: {loan.Remarks}";

            await conn.ExecuteAsync(new CommandDefinition(insertLedgerTxSql, new
            {
                TransactionDate = loan.LoanDate,
                VoucherNo = loan.LoanNo,
                LoanId = loanId,
                CustomerId = loan.CustomerId,
                LedgerAccountId = handoverAccountId,
                LedgerAccountName = loan.HandoverMode,
                FromAccountName = loan.HandoverMode,
                ToAccountName = loan.CustomerName,
                EntryType = "DEBIT",
                DebitAmount = loan.CashHandover,
                CreditAmount = 0m,
                Narration = narration,
                Actor = actor
            }, transaction: tx, cancellationToken: cancellationToken));

            await tx.CommitAsync(cancellationToken);
            return (await GetByIdAsync(loanId, cancellationToken))!;
        }
        catch (PostgresException ex)
        {
            await tx.RollbackAsync(cancellationToken);
            throw SqlSearchHelper.MapPostgresException(ex, "Loan");
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }
}

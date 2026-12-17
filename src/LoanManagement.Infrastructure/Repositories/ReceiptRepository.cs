using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Domain.Services;
using LoanManagement.Infrastructure.Data;
using Npgsql;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class ReceiptRepository : IReceiptRepository
{
    private readonly NpgsqlConnectionFactory _connectionFactory;
    private readonly ICurrentUserService? _currentUserService;

    public ReceiptRepository(NpgsqlConnectionFactory connectionFactory, ICurrentUserService? currentUserService = null)
    {
        _connectionFactory = connectionFactory;
        _currentUserService = currentUserService;
    }

    private string Actor => _currentUserService?.CurrentUsername ?? "SYSTEM";

    public async Task<IReadOnlyList<Customer>> SearchCustomersForReceiptAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        var (whereClause, parameters) = SqlSearchHelper.BuildTokenFilter(
            searchText,
            "c.name",
            "c.mobile_1",
            "c.mobile_2",
            "c.customer_id",
            "l.loan_no");

        var sql = $"""
            SELECT DISTINCT c.id, c.customer_id, c.name, c.date_of_birth, c.age, c.father_husband,
                            c.mobile_1, c.mobile_2, c.temp_address, c.permanent_address,
                            c.photo_path, c.doc1_path, c.doc2_path, c.doc3_path,
                            c.nominee_id, COALESCE(NULLIF(c.nominee_name, ''), n.name, '') AS nominee_name,
                            c.remarks, c.created_at, c.updated_at
            FROM customers c
            LEFT JOIN nominees n ON n.id = c.nominee_id
            LEFT JOIN loans l ON l.customer_id = c.id
            {whereClause}
            ORDER BY c.id DESC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<Customer>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<Receipt>> GetByLoanIdAsync(long loanId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, receipt_no, loan_id, customer_id, payment_date, payment_mode,
                   cash_amount, gpay_amount, bank_amount, installment_paid_amount, late_fee, total_amount,
                   receipt_customer_id, receipt_customer_name, receipt_customer_mobile, receipt_customer_address,
                   receipt_loan_no, receipt_plan_name, receipt_loan_amount,
                   previous_paid_amount, balance_after_payment, remarks, created_at, updated_at
            FROM receipts
            WHERE loan_id = @LoanId
            ORDER BY id DESC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<Receipt>(
            new CommandDefinition(sql, new { LoanId = loanId }, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<Receipt>> SearchReceiptsAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        var (whereClause, parameters) = SqlSearchHelper.BuildTokenFilter(
            searchText,
            "receipt_no",
            "receipt_customer_name",
            "receipt_customer_mobile",
            "receipt_loan_no",
            "receipt_customer_id");

        var sql = $"""
            SELECT id, receipt_no, loan_id, customer_id, payment_date, payment_mode,
                   cash_amount, gpay_amount, bank_amount, installment_paid_amount, late_fee, total_amount,
                   receipt_customer_id, receipt_customer_name, receipt_customer_mobile, receipt_customer_address,
                   receipt_loan_no, receipt_plan_name, receipt_loan_amount,
                   previous_paid_amount, balance_after_payment, remarks, created_at, updated_at
            FROM receipts
            {whereClause}
            ORDER BY id DESC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<Receipt>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<Receipt?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, receipt_no, loan_id, customer_id, payment_date, payment_mode,
                   cash_amount, gpay_amount, bank_amount, installment_paid_amount, late_fee, total_amount,
                   receipt_customer_id, receipt_customer_name, receipt_customer_mobile, receipt_customer_address,
                   receipt_loan_no, receipt_plan_name, receipt_loan_amount,
                   previous_paid_amount, balance_after_payment, remarks, created_at, updated_at
            FROM receipts
            WHERE id = @Id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<Receipt>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<Receipt> CreatePaymentReceiptTransactionAsync(
        long loanId,
        DateOnly paymentDate,
        string paymentMode,
        decimal cashAmount,
        decimal gpayAmount,
        decimal bankAmount,
        decimal lateFee,
        string? remarks,
        CancellationToken cancellationToken = default)
    {
        const string lockLoanSql = """
            SELECT l.id, l.loan_no, l.customer_id, l.plan_name, l.loan_amount, l.status
            FROM loans l
            WHERE l.id = @LoanId
            FOR UPDATE;
            """;

        const string loadCustomerSql = """
            SELECT id, customer_id, name, mobile_1, mobile_2, permanent_address
            FROM customers
            WHERE id = @CustomerId;
            """;

        const string lockInstallmentsSql = """
            SELECT id, loan_id, installment_no, due_date, due_amount, paid_amount, late_fee_paid, status, paid_date
            FROM loan_installments
            WHERE loan_id = @LoanId
            ORDER BY installment_no ASC
            FOR UPDATE;
            """;

        const string existingReceiptsSql = "SELECT receipt_no FROM receipts;";

        const string insertReceiptSql = """
            INSERT INTO receipts (
                receipt_no, loan_id, customer_id, payment_date, payment_mode,
                cash_amount, gpay_amount, bank_amount, installment_paid_amount, late_fee, total_amount,
                receipt_customer_id, receipt_customer_name, receipt_customer_mobile, receipt_customer_address,
                receipt_loan_no, receipt_plan_name, receipt_loan_amount,
                previous_paid_amount, balance_after_payment, remarks, created_by, updated_by)
            VALUES (
                @ReceiptNo, @LoanId, @CustomerId, @PaymentDate, @PaymentMode,
                @CashAmount, @GpayAmount, @BankAmount, @InstallmentPaidAmount, @LateFee, @TotalAmount,
                @ReceiptCustomerId, @ReceiptCustomerName, @ReceiptCustomerMobile, @ReceiptCustomerAddress,
                @ReceiptLoanNo, @ReceiptPlanName, @ReceiptLoanAmount,
                @PreviousPaidAmount, @BalanceAfterPayment, @Remarks, @Actor, @Actor)
            RETURNING id, receipt_no, loan_id, customer_id, payment_date, payment_mode,
                      cash_amount, gpay_amount, bank_amount, installment_paid_amount, late_fee, total_amount,
                      receipt_customer_id, receipt_customer_name, receipt_customer_mobile, receipt_customer_address,
                      receipt_loan_no, receipt_plan_name, receipt_loan_amount,
                      previous_paid_amount, balance_after_payment, remarks, created_at, updated_at;
            """;

        const string updateInstallmentSql = """
            UPDATE loan_installments
            SET paid_amount = @PaidAmount,
                late_fee_paid = @LateFeePaid,
                status = @Status,
                paid_date = @PaidDate,
                updated_by = @Actor
            WHERE id = @Id;
            """;

        const string insertAllocationSql = """
            INSERT INTO receipt_installment_allocations (receipt_id, installment_id, allocated_amount, created_by, updated_by)
            VALUES (@ReceiptId, @InstallmentId, @AllocatedAmount, @Actor, @Actor);
            """;

        const string closeLoanSql = "UPDATE loans SET status = 'CLOSED', updated_by = @Actor WHERE id = @LoanId;";

        await using var conn = await _connectionFactory.CreateOpenNpgsqlConnectionAsync(cancellationToken);
        await using var tx = await conn.BeginTransactionAsync(cancellationToken);

        try
        {
            var loan = await conn.QuerySingleOrDefaultAsync<Loan>(
                new CommandDefinition(lockLoanSql, new { LoanId = loanId }, transaction: tx, cancellationToken: cancellationToken))
                ?? throw new AppValidationException("Selected loan does not exist.");

            var customer = await conn.QuerySingleAsync<Customer>(
                new CommandDefinition(loadCustomerSql, new { CustomerId = loan.CustomerId }, transaction: tx, cancellationToken: cancellationToken));

            var installments = (await conn.QueryAsync<LoanInstallment>(
                new CommandDefinition(lockInstallmentsSql, new { LoanId = loanId }, transaction: tx, cancellationToken: cancellationToken))).ToList();

            var totalDue = installments.Sum(i => i.DueAmount);
            var previousPaid = installments.Sum(i => i.PaidAmount);
            var pendingBefore = decimal.Round(totalDue - previousPaid, 2, MidpointRounding.AwayFromZero);

            var totalCollected = decimal.Round(cashAmount + gpayAmount + bankAmount, 2, MidpointRounding.AwayFromZero);
            var installmentPaidAmount = decimal.Round(totalCollected - lateFee, 2, MidpointRounding.AwayFromZero);

            if (installmentPaidAmount > pendingBefore)
            {
                throw new AppValidationException(
                    $"Installment payment ({installmentPaidAmount:N2}) exceeds pending balance ({pendingBefore:N2}).");
            }

            var balanceAfterPayment = decimal.Round(pendingBefore - installmentPaidAmount, 2, MidpointRounding.AwayFromZero);

            var existingReceiptNos = await conn.QueryAsync<string>(
                new CommandDefinition(existingReceiptsSql, transaction: tx, cancellationToken: cancellationToken));
            var receiptNo = CustomerIdFormatter.FormatNextReceiptNo(existingReceiptNos);

            var receipt = new Receipt
            {
                ReceiptNo = receiptNo,
                LoanId = loan.Id,
                CustomerId = customer.Id,
                PaymentDate = paymentDate,
                PaymentMode = paymentMode,
                CashAmount = cashAmount,
                GpayAmount = gpayAmount,
                BankAmount = bankAmount,
                InstallmentPaidAmount = installmentPaidAmount,
                LateFee = lateFee,
                TotalAmount = totalCollected,
                ReceiptCustomerId = customer.CustomerId,
                ReceiptCustomerName = customer.Name,
                ReceiptCustomerMobile = customer.Mobile1 ?? customer.Mobile2,
                ReceiptCustomerAddress = customer.PermanentAddress,
                ReceiptLoanNo = loan.LoanNo,
                ReceiptPlanName = loan.PlanName,
                ReceiptLoanAmount = loan.LoanAmount,
                PreviousPaidAmount = previousPaid,
                BalanceAfterPayment = balanceAfterPayment,
                Remarks = remarks
            };

            var actor = Actor;
            var createdReceipt = await conn.QuerySingleAsync<Receipt>(
                new CommandDefinition(insertReceiptSql, new
                {
                    receipt.ReceiptNo,
                    receipt.LoanId,
                    receipt.CustomerId,
                    receipt.PaymentDate,
                    receipt.PaymentMode,
                    receipt.CashAmount,
                    receipt.GpayAmount,
                    receipt.BankAmount,
                    receipt.InstallmentPaidAmount,
                    receipt.LateFee,
                    receipt.TotalAmount,
                    receipt.ReceiptCustomerId,
                    receipt.ReceiptCustomerName,
                    receipt.ReceiptCustomerMobile,
                    receipt.ReceiptCustomerAddress,
                    receipt.ReceiptLoanNo,
                    receipt.ReceiptPlanName,
                    receipt.ReceiptLoanAmount,
                    receipt.PreviousPaidAmount,
                    receipt.BalanceAfterPayment,
                    receipt.Remarks,
                    Actor = actor
                }, transaction: tx, cancellationToken: cancellationToken));

            var remainingToAllocate = installmentPaidAmount;
            var lateFeeRemaining = lateFee;

            foreach (var inst in installments.Where(i => i.PaidAmount < i.DueAmount))
            {
                if (remainingToAllocate <= 0m && lateFeeRemaining <= 0m)
                {
                    break;
                }

                var needed = decimal.Round(inst.DueAmount - inst.PaidAmount, 2, MidpointRounding.AwayFromZero);
                var allocate = Math.Min(needed, remainingToAllocate);
                var applyLateFee = lateFeeRemaining > 0m ? lateFeeRemaining : 0m;

                if (allocate > 0m || applyLateFee > 0m)
                {
                    inst.PaidAmount = decimal.Round(inst.PaidAmount + allocate, 2, MidpointRounding.AwayFromZero);
                    inst.LateFeePaid = decimal.Round(inst.LateFeePaid + applyLateFee, 2, MidpointRounding.AwayFromZero);
                    inst.Status = inst.PaidAmount >= inst.DueAmount ? "PAID" : (inst.PaidAmount > 0m ? "PARTIAL" : "PENDING");
                    if (inst.PaidAmount > 0m || applyLateFee > 0m)
                    {
                        inst.PaidDate = paymentDate;
                    }

                    await conn.ExecuteAsync(
                        new CommandDefinition(updateInstallmentSql, new
                        {
                            inst.Id,
                            inst.PaidAmount,
                            inst.LateFeePaid,
                            inst.Status,
                            inst.PaidDate,
                            Actor = actor
                        }, transaction: tx, cancellationToken: cancellationToken));

                    if (allocate > 0m)
                    {
                        await conn.ExecuteAsync(
                            new CommandDefinition(
                                insertAllocationSql,
                                new { ReceiptId = createdReceipt.Id, InstallmentId = inst.Id, AllocatedAmount = allocate, Actor = actor },
                                transaction: tx,
                                cancellationToken: cancellationToken));
                    }

                    remainingToAllocate = decimal.Round(remainingToAllocate - allocate, 2, MidpointRounding.AwayFromZero);
                    lateFeeRemaining = 0m;
                }
            }

            if (lateFeeRemaining > 0m && installments.Count > 0)
            {
                var lastInst = installments[^1];
                lastInst.LateFeePaid = decimal.Round(lastInst.LateFeePaid + lateFeeRemaining, 2, MidpointRounding.AwayFromZero);
                await conn.ExecuteAsync(
                    new CommandDefinition(updateInstallmentSql, new
                    {
                        lastInst.Id,
                        lastInst.PaidAmount,
                        lastInst.LateFeePaid,
                        lastInst.Status,
                        lastInst.PaidDate,
                        Actor = actor
                    }, transaction: tx, cancellationToken: cancellationToken));
            }

            if (balanceAfterPayment <= 0m)
            {
                await conn.ExecuteAsync(
                    new CommandDefinition(closeLoanSql, new { LoanId = loanId, Actor = actor }, transaction: tx, cancellationToken: cancellationToken));
            }

            const string insertLedgerTxSql = """
                INSERT INTO ledger_transactions (
                    transaction_date, voucher_type, voucher_no, loan_id, receipt_id, customer_id,
                    ledger_account_id, ledger_account_name, from_account_name, to_account_name,
                    entry_type, debit_amount, credit_amount, narration, created_by, updated_by)
                VALUES (
                    @TransactionDate, 'RECEIPT_COLLECTION', @VoucherNo, @LoanId, @ReceiptId, @CustomerId,
                    @LedgerAccountId, @LedgerAccountName, @FromAccountName, @ToAccountName,
                    @EntryType, @DebitAmount, @CreditAmount, @Narration, @Actor, @Actor);
                """;

            async Task InsertCollectionCreditAsync(string accountName, decimal amount)
            {
                if (amount <= 0m) return;

                var accountId = await conn.ExecuteScalarAsync<long?>(
                    new CommandDefinition(
                        "SELECT id FROM ledger_account WHERE LOWER(account_name) = LOWER(@Name) LIMIT 1;",
                        new { Name = accountName },
                        transaction: tx,
                        cancellationToken: cancellationToken));

                await conn.ExecuteAsync(new CommandDefinition(insertLedgerTxSql, new
                {
                    TransactionDate = paymentDate,
                    VoucherNo = createdReceipt.ReceiptNo,
                    LoanId = loan.Id,
                    ReceiptId = createdReceipt.Id,
                    CustomerId = customer.Id,
                    LedgerAccountId = accountId,
                    LedgerAccountName = accountName,
                    FromAccountName = customer.Name,
                    ToAccountName = accountName,
                    EntryType = "CREDIT",
                    DebitAmount = 0m,
                    CreditAmount = amount,
                    Narration = $"Installment payment for loan {loan.LoanNo} (Receipt {createdReceipt.ReceiptNo})",
                    Actor = actor
                }, transaction: tx, cancellationToken: cancellationToken));
            }

            await InsertCollectionCreditAsync("CASH", cashAmount);
            await InsertCollectionCreditAsync("GPAY", gpayAmount);
            var bankAccountLabel = (paymentMode != "CASH" && paymentMode != "GPAY" && paymentMode != "BOTH" && paymentMode != "SPLIT" && paymentMode != "BANK")
                ? paymentMode
                : "Bank";
            await InsertCollectionCreditAsync(bankAccountLabel, bankAmount);

            await tx.CommitAsync(cancellationToken);
            return createdReceipt;
        }
        catch (PostgresException ex)
        {
            await tx.RollbackAsync(cancellationToken);
            throw SqlSearchHelper.MapPostgresException(ex, "Receipt");
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }
}

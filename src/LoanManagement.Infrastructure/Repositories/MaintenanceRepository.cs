using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;
using LoanManagement.Infrastructure.Data;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class MaintenanceRepository : IMaintenanceRepository
{
    private readonly NpgsqlConnectionFactory _connectionFactory;

    public MaintenanceRepository(NpgsqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<CleanupResult> CleanTransactionsAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = await _connectionFactory.CreateOpenNpgsqlConnectionAsync(cancellationToken);
        await using var tx = await conn.BeginTransactionAsync(cancellationToken);

        try
        {
            var receipts = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("SELECT COUNT(*) FROM receipts;", transaction: tx, cancellationToken: cancellationToken));
            var loans = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("SELECT COUNT(*) FROM loans;", transaction: tx, cancellationToken: cancellationToken));

            await conn.ExecuteAsync(new CommandDefinition(
                "TRUNCATE TABLE ledger_transactions, receipt_installment_allocations, receipts, loan_installments, loans RESTART IDENTITY;",
                transaction: tx,
                cancellationToken: cancellationToken));

            await tx.CommitAsync(cancellationToken);
            return new CleanupResult
            {
                DeletedReceipts = receipts,
                DeletedLoans = loans
            };
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<CleanupResult> CleanAllOperationalDataAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = await _connectionFactory.CreateOpenNpgsqlConnectionAsync(cancellationToken);
        await using var tx = await conn.BeginTransactionAsync(cancellationToken);

        try
        {
            var receipts = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("SELECT COUNT(*) FROM receipts;", transaction: tx, cancellationToken: cancellationToken));
            var loans = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("SELECT COUNT(*) FROM loans;", transaction: tx, cancellationToken: cancellationToken));
            var customers = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("SELECT COUNT(*) FROM customers;", transaction: tx, cancellationToken: cancellationToken));
            var nominees = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("SELECT COUNT(*) FROM nominees;", transaction: tx, cancellationToken: cancellationToken));
            var ledgerAccounts = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("SELECT COUNT(*) FROM ledger_account;", transaction: tx, cancellationToken: cancellationToken));

            await conn.ExecuteAsync(new CommandDefinition(
                "TRUNCATE TABLE ledger_transactions, receipt_installment_allocations, receipts, loan_installments, loans, customers, nominees, ledger_account RESTART IDENTITY;",
                transaction: tx,
                cancellationToken: cancellationToken));

            await tx.CommitAsync(cancellationToken);
            return new CleanupResult
            {
                DeletedReceipts = receipts,
                DeletedLoans = loans,
                DeletedCustomers = customers,
                DeletedNominees = nominees,
                DeletedLedgerAccounts = ledgerAccounts
            };
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<IReadOnlySet<string>> GetReferencedAttachmentPathsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT photo_path AS path FROM customers WHERE photo_path IS NOT NULL
            UNION
            SELECT doc1_path AS path FROM customers WHERE doc1_path IS NOT NULL
            UNION
            SELECT doc2_path AS path FROM customers WHERE doc2_path IS NOT NULL
            UNION
            SELECT doc3_path AS path FROM customers WHERE doc3_path IS NOT NULL
            UNION
            SELECT photo_path AS path FROM nominees WHERE photo_path IS NOT NULL
            UNION
            SELECT doc1_path AS path FROM nominees WHERE doc1_path IS NOT NULL;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var paths = await conn.QueryAsync<string>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return new HashSet<string>(paths.Where(p => !string.IsNullOrWhiteSpace(p)), StringComparer.OrdinalIgnoreCase);
    }
}

using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;
using Npgsql;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class LedgerAccountRepository : ILedgerAccountRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ICurrentUserService? _currentUserService;

    public LedgerAccountRepository(IDbConnectionFactory connectionFactory, ICurrentUserService? currentUserService = null)
    {
        _connectionFactory = connectionFactory;
        _currentUserService = currentUserService;
    }

    private string Actor => _currentUserService?.CurrentUsername ?? "SYSTEM";

    public async Task<IReadOnlyList<LedgerAccount>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        var (whereClause, parameters) = SqlSearchHelper.BuildTokenFilter(
            searchText,
            "la.account_name",
            "lg.group_name");

        var sql = $"""
            SELECT la.id,
                   la.account_name,
                   la.ledger_master_id,
                   COALESCE(lm.master_name, '') AS ledger_master_name,
                   lg.id AS ledger_group_id,
                   lg.group_name AS ledger_group_name,
                   la.opening_balance,
                   la.opening_date,
                   la.is_active,
                   la.created_at,
                   la.updated_at
            FROM ledger_account la
            LEFT JOIN ledger_master lm ON lm.id = la.ledger_master_id
            INNER JOIN ledger_group lg ON lg.id = COALESCE(la.ledger_group_id, lm.ledger_group_id)
            {whereClause}
            ORDER BY la.id DESC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<LedgerAccount>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<LedgerAccount>> GetHandoverAccountsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT la.id,
                   la.account_name,
                   la.ledger_master_id,
                   COALESCE(lm.master_name, '') AS ledger_master_name,
                   lg.id AS ledger_group_id,
                   lg.group_name AS ledger_group_name,
                   la.opening_balance,
                   la.opening_date,
                   la.is_active,
                   la.created_at,
                   la.updated_at
            FROM ledger_account la
            LEFT JOIN ledger_master lm ON lm.id = la.ledger_master_id
            INNER JOIN ledger_group lg ON lg.id = COALESCE(la.ledger_group_id, lm.ledger_group_id)
            WHERE la.is_active = TRUE
              AND (lg.group_code IN ('G017', 'G018') OR lg.group_name IN ('Cash-in-Hand', 'Bank Accounts'))
            ORDER BY la.account_name ASC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<LedgerAccount>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<LedgerAccount?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT la.id,
                   la.account_name,
                   la.ledger_master_id,
                   COALESCE(lm.master_name, '') AS ledger_master_name,
                   lg.id AS ledger_group_id,
                   lg.group_name AS ledger_group_name,
                   la.opening_balance,
                   la.opening_date,
                   la.is_active,
                   la.created_at,
                   la.updated_at
            FROM ledger_account la
            LEFT JOIN ledger_master lm ON lm.id = la.ledger_master_id
            INNER JOIN ledger_group lg ON lg.id = COALESCE(la.ledger_group_id, lm.ledger_group_id)
            WHERE la.id = @Id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<LedgerAccount>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<LedgerAccount> CreateAsync(LedgerAccount account, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO ledger_account (account_name, ledger_group_id, ledger_master_id, opening_balance, opening_date, is_active, created_by, updated_by)
            VALUES (@AccountName, @LedgerGroupId, @LedgerMasterId, @OpeningBalance, @OpeningDate, @IsActive, @Actor, @Actor)
            RETURNING id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        try
        {
            var id = await conn.ExecuteScalarAsync<long>(new CommandDefinition(sql, new
            {
                account.AccountName,
                account.LedgerGroupId,
                account.LedgerMasterId,
                account.OpeningBalance,
                account.OpeningDate,
                account.IsActive,
                Actor
            }, cancellationToken: cancellationToken));
            return (await GetByIdAsync(id, cancellationToken))!;
        }
        catch (PostgresException ex)
        {
            throw SqlSearchHelper.MapPostgresException(ex, "Ledger Account");
        }
    }

    public async Task<LedgerAccount> UpdateAsync(LedgerAccount account, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE ledger_account
            SET account_name = @AccountName,
                ledger_group_id = @LedgerGroupId,
                ledger_master_id = @LedgerMasterId,
                opening_balance = @OpeningBalance,
                opening_date = @OpeningDate,
                is_active = @IsActive,
                updated_by = @Actor
            WHERE id = @Id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        try
        {
            await conn.ExecuteAsync(new CommandDefinition(sql, new
            {
                account.Id,
                account.AccountName,
                account.LedgerGroupId,
                account.LedgerMasterId,
                account.OpeningBalance,
                account.OpeningDate,
                account.IsActive,
                Actor
            }, cancellationToken: cancellationToken));
            return (await GetByIdAsync(account.Id, cancellationToken))!;
        }
        catch (PostgresException ex)
        {
            throw SqlSearchHelper.MapPostgresException(ex, "Ledger Account");
        }
    }

    public async Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM ledger_account WHERE id = @Id;";
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        try
        {
            await conn.ExecuteAsync(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
        }
        catch (PostgresException ex)
        {
            throw SqlSearchHelper.MapPostgresException(ex, "Ledger Account");
        }
    }
}

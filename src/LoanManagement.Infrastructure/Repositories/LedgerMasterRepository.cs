using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class LedgerMasterRepository : ILedgerMasterRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public LedgerMasterRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<LedgerMaster>> GetActiveByGroupIdAsync(long ledgerGroupId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, master_code, master_name, ledger_group_id, is_active, created_at
            FROM ledger_master
            WHERE ledger_group_id = @LedgerGroupId
              AND is_active = TRUE
            ORDER BY master_name ASC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<LedgerMaster>(
            new CommandDefinition(sql, new { LedgerGroupId = ledgerGroupId }, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<LedgerMaster?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, master_code, master_name, ledger_group_id, is_active, created_at
            FROM ledger_master
            WHERE id = @Id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<LedgerMaster>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }
}

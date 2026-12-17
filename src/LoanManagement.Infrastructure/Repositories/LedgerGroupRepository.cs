using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class LedgerGroupRepository : ILedgerGroupRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public LedgerGroupRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<LedgerGroup>> GetActiveGroupsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, group_code, group_name, nature, is_active, created_at
            FROM ledger_group
            WHERE is_active = TRUE
            ORDER BY group_name ASC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<LedgerGroup>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<LedgerGroup?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, group_code, group_name, nature, is_active, created_at
            FROM ledger_group
            WHERE id = @Id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<LedgerGroup>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }
}

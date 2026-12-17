using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;
using Npgsql;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class PlanRepository : IPlanRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ICurrentUserService? _currentUserService;

    public PlanRepository(IDbConnectionFactory connectionFactory, ICurrentUserService? currentUserService = null)
    {
        _connectionFactory = connectionFactory;
        _currentUserService = currentUserService;
    }

    private string Actor => _currentUserService?.CurrentUsername ?? "SYSTEM";

    public async Task<IReadOnlyList<Plan>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, name, roi, duration, created_at, updated_at
            FROM plans
            ORDER BY id ASC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<Plan>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<Plan?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, name, roi, duration, created_at, updated_at
            FROM plans
            WHERE id = @Id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<Plan>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<Plan> CreateAsync(Plan plan, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO plans (name, roi, duration, created_by, updated_by)
            VALUES (@Name, @Roi, @Duration, @Actor, @Actor)
            RETURNING id, name, roi, duration, created_at, updated_at;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        try
        {
            return await conn.QuerySingleAsync<Plan>(new CommandDefinition(sql, new
            {
                plan.Name,
                plan.Roi,
                plan.Duration,
                Actor
            }, cancellationToken: cancellationToken));
        }
        catch (PostgresException ex)
        {
            throw SqlSearchHelper.MapPostgresException(ex, "Plan");
        }
    }

    public async Task<Plan> UpdateAsync(Plan plan, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE plans
            SET name = @Name,
                roi = @Roi,
                duration = @Duration,
                updated_by = @Actor
            WHERE id = @Id
            RETURNING id, name, roi, duration, created_at, updated_at;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        try
        {
            return await conn.QuerySingleAsync<Plan>(new CommandDefinition(sql, new
            {
                plan.Id,
                plan.Name,
                plan.Roi,
                plan.Duration,
                Actor
            }, cancellationToken: cancellationToken));
        }
        catch (PostgresException ex)
        {
            throw SqlSearchHelper.MapPostgresException(ex, "Plan");
        }
    }

    public async Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM plans WHERE id = @Id;";
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        try
        {
            await conn.ExecuteAsync(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
        }
        catch (PostgresException ex)
        {
            throw SqlSearchHelper.MapPostgresException(ex, "Plan");
        }
    }
}

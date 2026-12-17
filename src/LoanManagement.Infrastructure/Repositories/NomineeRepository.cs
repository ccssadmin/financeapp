using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;
using Npgsql;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class NomineeRepository : INomineeRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ICurrentUserService? _currentUserService;

    public NomineeRepository(IDbConnectionFactory connectionFactory, ICurrentUserService? currentUserService = null)
    {
        _connectionFactory = connectionFactory;
        _currentUserService = currentUserService;
    }

    private string Actor => _currentUserService?.CurrentUsername ?? "SYSTEM";

    public async Task<IReadOnlyList<Nominee>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        var (whereClause, parameters) = SqlSearchHelper.BuildTokenFilter(searchText, "name", "mobile", "address");
        var sql = $"""
            SELECT id, name, age, father_husband, mobile, address, photo_path, doc1_path, remarks, created_at, updated_at
            FROM nominees
            {whereClause}
            ORDER BY id DESC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<Nominee>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<Nominee?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, name, age, father_husband, mobile, address, photo_path, doc1_path, remarks, created_at, updated_at
            FROM nominees
            WHERE id = @Id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<Nominee>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<Nominee> CreateAsync(Nominee nominee, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO nominees (name, age, father_husband, mobile, address, photo_path, doc1_path, remarks, created_by, updated_by)
            VALUES (@Name, @Age, @FatherHusband, @Mobile, @Address, @PhotoPath, @Doc1Path, @Remarks, @Actor, @Actor)
            RETURNING id, name, age, father_husband, mobile, address, photo_path, doc1_path, remarks, created_at, updated_at;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleAsync<Nominee>(new CommandDefinition(sql, new
        {
            nominee.Name,
            nominee.Age,
            nominee.FatherHusband,
            nominee.Mobile,
            nominee.Address,
            nominee.PhotoPath,
            nominee.Doc1Path,
            nominee.Remarks,
            Actor
        }, cancellationToken: cancellationToken));
    }

    public async Task<Nominee> UpdateAsync(Nominee nominee, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE nominees
            SET name = @Name,
                age = @Age,
                father_husband = @FatherHusband,
                mobile = @Mobile,
                address = @Address,
                photo_path = @PhotoPath,
                doc1_path = @Doc1Path,
                remarks = @Remarks,
                updated_by = @Actor
            WHERE id = @Id
            RETURNING id, name, age, father_husband, mobile, address, photo_path, doc1_path, remarks, created_at, updated_at;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleAsync<Nominee>(new CommandDefinition(sql, new
        {
            nominee.Id,
            nominee.Name,
            nominee.Age,
            nominee.FatherHusband,
            nominee.Mobile,
            nominee.Address,
            nominee.PhotoPath,
            nominee.Doc1Path,
            nominee.Remarks,
            Actor
        }, cancellationToken: cancellationToken));
    }

    public async Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM nominees WHERE id = @Id;";
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        try
        {
            await conn.ExecuteAsync(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
        }
        catch (PostgresException ex)
        {
            throw SqlSearchHelper.MapPostgresException(ex, "Nominee");
        }
    }
}

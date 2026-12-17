using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Licensing;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ICurrentUserService? _currentUserService;

    public UserRepository(IDbConnectionFactory connectionFactory, ICurrentUserService? currentUserService = null)
    {
        _connectionFactory = connectionFactory;
        _currentUserService = currentUserService;
    }

    private string Actor => _currentUserService?.CurrentUsername ?? "SYSTEM";

    public async Task<AppUser?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, username, full_name, role, password_hash, is_active, last_login_at,
                   created_by, updated_by, created_at, updated_at
            FROM app_users
            WHERE LOWER(username) = LOWER(@Username);
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<AppUser>(
            new CommandDefinition(sql, new { Username = username }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<AppUser>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, username, full_name, role, password_hash, is_active, last_login_at,
                   created_by, updated_by, created_at, updated_at
            FROM app_users
            ORDER BY CASE WHEN role = 'ADMIN' THEN 0 ELSE 1 END, username;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return (await conn.QueryAsync<AppUser>(new CommandDefinition(sql, cancellationToken: cancellationToken))).ToList();
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.ExecuteScalarAsync<int>(
            new CommandDefinition("SELECT COUNT(*) FROM app_users;", cancellationToken: cancellationToken));
    }

    public async Task<AppUser> CreateAsync(AppUser user, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO app_users (username, full_name, role, password_hash, is_active, created_by, updated_by)
            VALUES (@Username, @FullName, @Role, @PasswordHash, @IsActive, @Actor, @Actor)
            RETURNING id, username, full_name, role, password_hash, is_active, last_login_at,
                      created_by, updated_by, created_at, updated_at;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleAsync<AppUser>(
            new CommandDefinition(sql, new
            {
                user.Username,
                user.FullName,
                user.Role,
                user.PasswordHash,
                user.IsActive,
                Actor
            }, cancellationToken: cancellationToken));
    }

    public async Task<AppUser> UpdateUserAsync(AppUser user, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE app_users
            SET full_name = @FullName,
                role = @Role,
                is_active = @IsActive,
                updated_by = @Actor
            WHERE id = @Id
            RETURNING id, username, full_name, role, password_hash, is_active, last_login_at,
                      created_by, updated_by, created_at, updated_at;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleAsync<AppUser>(
            new CommandDefinition(sql, new
            {
                user.Id,
                user.FullName,
                user.Role,
                user.IsActive,
                Actor
            }, cancellationToken: cancellationToken));
    }

    public async Task UpdateLastLoginAsync(long userId, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE app_users SET last_login_at = CURRENT_TIMESTAMP, updated_by = @Actor WHERE id = @Id;";
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await conn.ExecuteAsync(new CommandDefinition(sql, new { Id = userId, Actor }, cancellationToken: cancellationToken));
    }

    public async Task UpdatePasswordHashAsync(long userId, string passwordHash, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE app_users SET password_hash = @PasswordHash, updated_by = @Actor WHERE id = @Id;";
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await conn.ExecuteAsync(
            new CommandDefinition(sql, new { Id = userId, PasswordHash = passwordHash, Actor }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<RoleMenuPermission>> GetRolePermissionsAsync(string role, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, role, module_key, module_label, is_allowed, created_by, updated_by, created_at, updated_at
            FROM role_menu_permissions
            WHERE UPPER(role) = UPPER(@Role)
            ORDER BY id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return (await conn.QueryAsync<RoleMenuPermission>(
            new CommandDefinition(sql, new { Role = role }, cancellationToken: cancellationToken))).ToList();
    }

    public async Task SaveRolePermissionsAsync(string role, IReadOnlyList<RoleMenuPermission> permissions, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO role_menu_permissions (role, module_key, module_label, is_allowed, created_by, updated_by)
            VALUES (@Role, @ModuleKey, @ModuleLabel, @IsAllowed, @Actor, @Actor)
            ON CONFLICT (role, module_key)
            DO UPDATE SET
                is_allowed = EXCLUDED.is_allowed,
                updated_by = @Actor;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        using var tx = conn.BeginTransaction();
        foreach (var perm in permissions)
        {
            await conn.ExecuteAsync(new CommandDefinition(sql, new
            {
                Role = role.ToUpperInvariant(),
                perm.ModuleKey,
                perm.ModuleLabel,
                perm.IsAllowed,
                Actor
            }, tx, cancellationToken: cancellationToken));
        }

        tx.Commit();
    }
}

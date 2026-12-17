using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Licensing;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class LicenseRepository : ILicenseRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ICurrentUserService? _currentUserService;

    public LicenseRepository(IDbConnectionFactory connectionFactory, ICurrentUserService? currentUserService = null)
    {
        _connectionFactory = connectionFactory;
        _currentUserService = currentUserService;
    }

    private string Actor => _currentUserService?.CurrentUsername ?? "SYSTEM";

    public async Task<DateOnly> GetServerDateAsync(CancellationToken cancellationToken = default)
    {
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.ExecuteScalarAsync<DateOnly>(
            new CommandDefinition("SELECT CURRENT_DATE;", cancellationToken: cancellationToken));
    }

    public async Task<AppLicense?> GetByInstallationIdAsync(string installationId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, installation_id, trial_days, trial_started_at, trial_ends_at,
                   license_status, license_key, licensed_to, license_issued_at, license_expires_at,
                   last_verified_at, created_at, updated_at
            FROM app_license
            WHERE installation_id = @InstallationId;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<AppLicense>(
            new CommandDefinition(sql, new { InstallationId = installationId }, cancellationToken: cancellationToken));
    }

    public async Task<AppLicense> CreateAsync(AppLicense license, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO app_license (
                installation_id, trial_days, trial_started_at, trial_ends_at,
                license_status, license_key, licensed_to, license_issued_at, license_expires_at, last_verified_at,
                created_by, updated_by)
            VALUES (
                @InstallationId, @TrialDays, @TrialStartedAt, @TrialEndsAt,
                @LicenseStatus, @LicenseKey, @LicensedTo, @LicenseIssuedAt, @LicenseExpiresAt, @LastVerifiedAt,
                @Actor, @Actor)
            RETURNING id, installation_id, trial_days, trial_started_at, trial_ends_at,
                      license_status, license_key, licensed_to, license_issued_at, license_expires_at,
                      last_verified_at, created_at, updated_at;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleAsync<AppLicense>(new CommandDefinition(sql, new
        {
            license.InstallationId,
            license.TrialDays,
            license.TrialStartedAt,
            license.TrialEndsAt,
            license.LicenseStatus,
            license.LicenseKey,
            license.LicensedTo,
            license.LicenseIssuedAt,
            license.LicenseExpiresAt,
            license.LastVerifiedAt,
            Actor
        }, cancellationToken: cancellationToken));
    }

    public async Task<AppLicense> UpdateAsync(AppLicense license, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE app_license
            SET trial_days = @TrialDays,
                trial_started_at = @TrialStartedAt,
                trial_ends_at = @TrialEndsAt,
                license_status = @LicenseStatus,
                license_key = @LicenseKey,
                licensed_to = @LicensedTo,
                license_issued_at = @LicenseIssuedAt,
                license_expires_at = @LicenseExpiresAt,
                last_verified_at = @LastVerifiedAt,
                updated_by = @Actor
            WHERE id = @Id
            RETURNING id, installation_id, trial_days, trial_started_at, trial_ends_at,
                      license_status, license_key, licensed_to, license_issued_at, license_expires_at,
                      last_verified_at, created_at, updated_at;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleAsync<AppLicense>(new CommandDefinition(sql, new
        {
            license.Id,
            license.TrialDays,
            license.TrialStartedAt,
            license.TrialEndsAt,
            license.LicenseStatus,
            license.LicenseKey,
            license.LicensedTo,
            license.LicenseIssuedAt,
            license.LicenseExpiresAt,
            license.LastVerifiedAt,
            Actor
        }, cancellationToken: cancellationToken));
    }
}

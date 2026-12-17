namespace LoanManagement.Domain.Licensing;

public sealed class AppUser
{
    public long Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "ADMIN";
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastLoginAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public string UpdatedBy { get; set; } = "SYSTEM";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class RoleMenuPermission
{
    public long Id { get; set; }
    public string Role { get; set; } = "USER";
    public string ModuleKey { get; set; } = string.Empty;
    public string ModuleLabel { get; set; } = string.Empty;
    public bool IsAllowed { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public string UpdatedBy { get; set; } = "SYSTEM";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class AppLicense
{
    public long Id { get; set; }
    public string InstallationId { get; set; } = "DEFAULT";
    public int TrialDays { get; set; } = 15;
    public DateOnly TrialStartedAt { get; set; }
    public DateOnly TrialEndsAt { get; set; }
    public string LicenseStatus { get; set; } = "TRIAL";
    public string? LicenseKey { get; set; }
    public string? LicensedTo { get; set; }
    public DateOnly? LicenseIssuedAt { get; set; }
    public DateOnly? LicenseExpiresAt { get; set; }
    public DateTimeOffset LastVerifiedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class LicensePayload
{
    public int Version { get; set; } = 1;
    public string LicenseId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Plan { get; set; } = "ANNUAL_1Y";
    public DateOnly IssuedAt { get; set; }
    public DateOnly ExpiresAt { get; set; }
}

public sealed class LicenseEvaluation
{
    public string Status { get; init; } = "TRIAL";
    public bool IsAccessAllowed { get; init; }
    public int DaysRemaining { get; init; }
    public int TrialDays { get; init; }
    public string? LicensedTo { get; init; }
    public DateOnly? ExpiresAt { get; init; }
    public string BannerMessage { get; init; } = string.Empty;
}

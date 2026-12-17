using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Licensing;

namespace LoanManagement.Application.Services;

public sealed class AuthService
{
    private readonly IUserRepository _userRepository;

    public AuthService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task EnsureDefaultAdminAsync(CancellationToken cancellationToken = default)
    {
        var admin = await _userRepository.GetByUsernameAsync("admin", cancellationToken);
        if (admin is null)
        {
            await _userRepository.CreateAsync(new AppUser
            {
                Username = "admin",
                FullName = "Administrator",
                Role = "ADMIN",
                PasswordHash = PasswordHasher.HashPassword("admin123"),
                IsActive = true
            }, cancellationToken);
        }

        var standardUser = await _userRepository.GetByUsernameAsync("user", cancellationToken);
        if (standardUser is null)
        {
            await _userRepository.CreateAsync(new AppUser
            {
                Username = "user",
                FullName = "Standard User",
                Role = "USER",
                PasswordHash = PasswordHasher.HashPassword("user123"),
                IsActive = true
            }, cancellationToken);
        }
    }

    public async Task<AppUser> LoginAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new AppValidationException("Username is required.");
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new AppValidationException("Password is required.");
        }

        var user = await _userRepository.GetByUsernameAsync(username.Trim(), cancellationToken);
        if (user is null || !user.IsActive || !PasswordHasher.VerifyPassword(password, user.PasswordHash))
        {
            throw new AppValidationException("Invalid username or password.");
        }

        await _userRepository.UpdateLastLoginAsync(user.Id, cancellationToken);
        return user;
    }

    public async Task ChangePasswordAsync(
        string username,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            throw new AppValidationException("New password must be at least 6 characters.");
        }

        var user = await _userRepository.GetByUsernameAsync(username.Trim(), cancellationToken)
            ?? throw new AppValidationException("User account not found.");

        if (!PasswordHasher.VerifyPassword(currentPassword, user.PasswordHash))
        {
            throw new AppValidationException("Current password is incorrect.");
        }

        await _userRepository.UpdatePasswordHashAsync(user.Id, PasswordHasher.HashPassword(newPassword), cancellationToken);
    }

    public Task<IReadOnlyList<AppUser>> GetAllUsersAsync(CancellationToken cancellationToken = default) =>
        _userRepository.GetAllAsync(cancellationToken);

    public async Task<AppUser> SaveUserAsync(
        long id,
        string username,
        string fullName,
        string role,
        bool isActive,
        string? initialPassword = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new AppValidationException("Username is mandatory.");
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new AppValidationException("Full Name is mandatory.");
        }

        var normalizedRole = string.Equals(role?.Trim(), "ADMIN", StringComparison.OrdinalIgnoreCase)
            ? "ADMIN"
            : "USER";

        if (id == 0)
        {
            if (string.IsNullOrWhiteSpace(initialPassword) || initialPassword.Length < 6)
            {
                throw new AppValidationException("Password must be at least 6 characters for a new user.");
            }

            var existing = await _userRepository.GetByUsernameAsync(username.Trim(), cancellationToken);
            if (existing is not null)
            {
                throw new AppValidationException($"Username '{username.Trim()}' already exists.");
            }

            return await _userRepository.CreateAsync(new AppUser
            {
                Username = username.Trim(),
                FullName = fullName.Trim(),
                Role = normalizedRole,
                PasswordHash = PasswordHasher.HashPassword(initialPassword),
                IsActive = isActive
            }, cancellationToken);
        }

        if (string.Equals(username.Trim(), "admin", StringComparison.OrdinalIgnoreCase) && (!isActive || normalizedRole != "ADMIN"))
        {
            throw new AppValidationException("Default 'admin' account must remain active with ADMIN role.");
        }

        return await _userRepository.UpdateUserAsync(new AppUser
        {
            Id = id,
            Username = username.Trim(),
            FullName = fullName.Trim(),
            Role = normalizedRole,
            IsActive = isActive
        }, cancellationToken);
    }

    public async Task ResetUserPasswordAsync(long userId, string newPassword, CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            throw new AppValidationException("Select a valid user.");
        }

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            throw new AppValidationException("New password must be at least 6 characters.");
        }

        await _userRepository.UpdatePasswordHashAsync(userId, PasswordHasher.HashPassword(newPassword), cancellationToken);
    }

    public Task<IReadOnlyList<RoleMenuPermission>> GetRolePermissionsAsync(string role, CancellationToken cancellationToken = default) =>
        _userRepository.GetRolePermissionsAsync(role, cancellationToken);

    public async Task SaveRolePermissionsAsync(string role, IReadOnlyList<RoleMenuPermission> permissions, CancellationToken cancellationToken = default)
    {
        if (string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase))
        {
            throw new AppValidationException("ADMIN role always retains full menu access.");
        }

        await _userRepository.SaveRolePermissionsAsync("USER", permissions, cancellationToken);
    }

    public async Task<IReadOnlySet<string>> GetAllowedModuleKeysAsync(string role, CancellationToken cancellationToken = default)
    {
        if (string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Dashboard", "Customer", "Nominee", "Plans", "Ledger",
                "Loans", "Receipts", "Reports", "Maintenance", "CompanyUsers"
            };
        }

        var perms = await _userRepository.GetRolePermissionsAsync("USER", cancellationToken);
        var set = perms.Where(p => p.IsAllowed && !string.Equals(p.ModuleKey, "CompanyUsers", StringComparison.OrdinalIgnoreCase))
            .Select(p => p.ModuleKey)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (set.Count == 0)
        {
            set.Add("Dashboard");
        }

        return set;
    }
}

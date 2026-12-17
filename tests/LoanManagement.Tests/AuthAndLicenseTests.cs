using LoanManagement.Application.Services;
using LoanManagement.Domain.Licensing;
using LoanManagement.LicenseKeyGen;
using LoanManagement.Tests.Fakes;
using Xunit;

namespace LoanManagement.Tests;

public sealed class AuthAndLicenseTests
{
    [Fact]
    public async Task AuthService_SeedsDefaultAdmin_AuthenticatesAndChangesPassword()
    {
        var userRepo = new FakeUserRepository();
        var auth = new AuthService(userRepo);

        await auth.EnsureDefaultAdminAsync();
        var admin = await auth.LoginAsync("admin", "admin123");
        Assert.Equal("admin", admin.Username);
        Assert.Equal("ADMIN", admin.Role);

        var standardUser = await auth.LoginAsync("user", "user123");
        Assert.Equal("user", standardUser.Username);
        Assert.Equal("USER", standardUser.Role);

        var adminMenus = await auth.GetAllowedModuleKeysAsync("ADMIN");
        Assert.Contains("CompanyUsers", adminMenus);
        Assert.Contains("Reports", adminMenus);

        var userMenus = await auth.GetAllowedModuleKeysAsync("USER");
        Assert.Contains("Dashboard", userMenus);
        Assert.Contains("Receipts", userMenus);
        Assert.DoesNotContain("CompanyUsers", userMenus);
        Assert.DoesNotContain("Ledger", userMenus);

        await Assert.ThrowsAsync<AppValidationException>(() => auth.LoginAsync("admin", "wrong"));

        await auth.ChangePasswordAsync("admin", "admin123", "newpass123");
        await Assert.ThrowsAsync<AppValidationException>(() => auth.LoginAsync("admin", "admin123"));
        var updatedLogin = await auth.LoginAsync("admin", "newpass123");
        Assert.Equal(admin.Id, updatedLogin.Id);
    }

    [Fact]
    public void LicenseSigner_GeneratesAndRenewsValidOneYearKeys_AndRejectsTampering()
    {
        var issued = new DateOnly(2026, 12, 13);
        var (key, payload) = LicenseSigner.CreateLicense("Ramesh Finance", years: 1, issuedOn: issued);

        Assert.StartsWith("LMS1.", key);
        Assert.Equal(new DateOnly(2027, 12, 13), payload.ExpiresAt);
        Assert.True(LicenseCrypto.TryVerifyAndParse(key, out var parsed, out _));
        Assert.Equal("Ramesh Finance", parsed!.CustomerName);

        // Tamper one character in payload segment
        var segments = key.Split('.');
        var tamperedChar = segments[1][0] == 'A' ? 'B' : 'A';
        var tamperedKey = $"{segments[0]}.{tamperedChar}{segments[1][1..]}.{segments[2]}";
        Assert.False(LicenseCrypto.TryVerifyAndParse(tamperedKey, out _, out _));

        // Renew for +1 year from current expiry (2027-12-13 -> 2028-12-13)
        var (renewedKey, renewedPayload) = LicenseSigner.RenewLicense(key, additionalYears: 1, today: new DateOnly(2027, 12, 1));
        Assert.Equal(new DateOnly(2028, 12, 13), renewedPayload.ExpiresAt);
        Assert.True(LicenseCrypto.TryVerifyAndParse(renewedKey, out _, out _));
    }

    [Fact]
    public async Task LicenseService_Supports15And30DayTrial_Expiry_AndKeyActivation()
    {
        var repo = new FakeLicenseRepository { ServerDate = new DateOnly(2026, 12, 13) };
        var service = new LicenseService(repo);

        // Starts in 15-day trial
        var eval15 = await service.GetStatusAsync(15);
        Assert.Equal("TRIAL", eval15.Status);
        Assert.True(eval15.IsAccessAllowed);
        Assert.Equal(15, eval15.DaysRemaining);

        // Switch to 30-day trial model
        var eval30 = await service.SetTrialModelAsync(30);
        Assert.Equal("TRIAL", eval30.Status);
        Assert.Equal(30, eval30.DaysRemaining);

        // Advance past 30 days -> EXPIRED
        repo.ServerDate = new DateOnly(2027, 1, 15);
        var expired = await service.GetStatusAsync(30);
        Assert.Equal("EXPIRED", expired.Status);
        Assert.False(expired.IsAccessAllowed);

        // Activate 1-year license key
        var (key, _) = LicenseSigner.CreateLicense("Ramesh Finance", years: 1, issuedOn: repo.ServerDate);
        var licensed = await service.ActivateLicenseAsync(key);
        Assert.Equal("LICENSED", licensed.Status);
        Assert.True(licensed.IsAccessAllowed);
        Assert.Equal("Ramesh Finance", licensed.LicensedTo);
        Assert.Equal(new DateOnly(2028, 1, 15), licensed.ExpiresAt);
    }
}

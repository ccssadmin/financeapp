using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Licensing;

namespace LoanManagement.Application.Services;

public sealed class LicenseService
{
    public const string DefaultInstallationId = "PRIMARY_INSTALLATION";
    private readonly ILicenseRepository _licenseRepository;

    public LicenseService(ILicenseRepository licenseRepository)
    {
        _licenseRepository = licenseRepository;
    }

    public async Task<LicenseEvaluation> GetStatusAsync(int defaultTrialDays = 15, CancellationToken cancellationToken = default)
    {
        var serverDate = await _licenseRepository.GetServerDateAsync(cancellationToken);
        var license = await GetOrCreateLicenseRecordAsync(defaultTrialDays, serverDate, cancellationToken);
        var evaluation = LicenseCrypto.Evaluate(license, serverDate);

        if (!string.Equals(license.LicenseStatus, evaluation.Status, StringComparison.OrdinalIgnoreCase))
        {
            license.LicenseStatus = evaluation.Status;
            license.LastVerifiedAt = DateTimeOffset.UtcNow;
            await _licenseRepository.UpdateAsync(license, cancellationToken);
        }

        return evaluation;
    }

    public async Task<LicenseEvaluation> SetTrialModelAsync(int trialDays, CancellationToken cancellationToken = default)
    {
        if (trialDays is not (15 or 30))
        {
            throw new AppValidationException("Trial model must be 15 or 30 days.");
        }

        var serverDate = await _licenseRepository.GetServerDateAsync(cancellationToken);
        var license = await GetOrCreateLicenseRecordAsync(trialDays, serverDate, cancellationToken);

        if (string.Equals(license.LicenseStatus, "LICENSED", StringComparison.OrdinalIgnoreCase))
        {
            throw new AppValidationException("Application is already licensed.");
        }

        license.TrialDays = trialDays;
        license.TrialEndsAt = license.TrialStartedAt.AddDays(trialDays);
        license.LastVerifiedAt = DateTimeOffset.UtcNow;

        var eval = LicenseCrypto.Evaluate(license, serverDate);
        license.LicenseStatus = eval.Status;
        await _licenseRepository.UpdateAsync(license, cancellationToken);
        return eval;
    }

    public async Task<LicenseEvaluation> ActivateLicenseAsync(string licenseKey, CancellationToken cancellationToken = default)
    {
        if (!LicenseCrypto.TryVerifyAndParse(licenseKey, out var payload, out var error) || payload is null)
        {
            throw new AppValidationException(error ?? "Invalid license key.");
        }

        var serverDate = await _licenseRepository.GetServerDateAsync(cancellationToken);
        if (payload.ExpiresAt < serverDate)
        {
            throw new AppValidationException($"This license key expired on {payload.ExpiresAt:dd-MM-yyyy}.");
        }

        var license = await GetOrCreateLicenseRecordAsync(15, serverDate, cancellationToken);
        license.LicenseStatus = "LICENSED";
        license.LicenseKey = licenseKey.Trim();
        license.LicensedTo = payload.CustomerName;
        license.LicenseIssuedAt = payload.IssuedAt;
        license.LicenseExpiresAt = payload.ExpiresAt;
        license.LastVerifiedAt = DateTimeOffset.UtcNow;

        await _licenseRepository.UpdateAsync(license, cancellationToken);
        return LicenseCrypto.Evaluate(license, serverDate);
    }

    private async Task<AppLicense> GetOrCreateLicenseRecordAsync(
        int defaultTrialDays,
        DateOnly serverDate,
        CancellationToken cancellationToken)
    {
        var existing = await _licenseRepository.GetByInstallationIdAsync(DefaultInstallationId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var validTrialDays = defaultTrialDays == 30 ? 30 : 15;
        return await _licenseRepository.CreateAsync(new AppLicense
        {
            InstallationId = DefaultInstallationId,
            TrialDays = validTrialDays,
            TrialStartedAt = serverDate,
            TrialEndsAt = serverDate.AddDays(validTrialDays),
            LicenseStatus = "TRIAL",
            LastVerifiedAt = DateTimeOffset.UtcNow
        }, cancellationToken);
    }
}

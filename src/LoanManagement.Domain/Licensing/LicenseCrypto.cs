using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LoanManagement.Domain.Licensing;

public static class LicenseCrypto
{
    public const string TokenPrefix = "LMS1";

    // ECDSA P-256 Public Key (SPKI Base64) — safe to embed in client for signature verification only.
    private const string PublicKeyBase64 =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE2gFGLO8IL13TnBfx9c/M3HgIl2ZmdZ7E7M2gu00AgQntkgI72vUo5RCeeswjkSRzA8JxjUPeiV8uBLUFD8wXHA==";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static bool TryVerifyAndParse(string? licenseKey, out LicensePayload? payload, out string? error)
    {
        payload = null;
        error = null;

        if (string.IsNullOrWhiteSpace(licenseKey))
        {
            error = "License key is empty.";
            return false;
        }

        var parts = licenseKey.Trim().Split('.');
        if (parts.Length != 3 || !string.Equals(parts[0], TokenPrefix, StringComparison.Ordinal))
        {
            error = "Invalid license key format.";
            return false;
        }

        byte[] payloadBytes;
        byte[] signatureBytes;
        try
        {
            payloadBytes = Base64UrlDecode(parts[1]);
            signatureBytes = Base64UrlDecode(parts[2]);
        }
        catch
        {
            error = "License key encoding is corrupted.";
            return false;
        }

        try
        {
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(PublicKeyBase64), out _);
            if (!ecdsa.VerifyData(payloadBytes, signatureBytes, HashAlgorithmName.SHA256))
            {
                error = "License key signature is invalid.";
                return false;
            }
        }
        catch
        {
            error = "Unable to verify license key signature.";
            return false;
        }

        try
        {
            var json = Encoding.UTF8.GetString(payloadBytes);
            payload = JsonSerializer.Deserialize<LicensePayload>(json, JsonOptions);
            if (payload is null || string.IsNullOrWhiteSpace(payload.CustomerName) || payload.ExpiresAt < payload.IssuedAt)
            {
                error = "License key payload is invalid.";
                return false;
            }

            return true;
        }
        catch
        {
            error = "Unable to read license key payload.";
            return false;
        }
    }

    public static LicenseEvaluation Evaluate(AppLicense license, DateOnly currentServerDate)
    {
        if (string.Equals(license.LicenseStatus, "LICENSED", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(license.LicenseKey) &&
            TryVerifyAndParse(license.LicenseKey, out var payload, out _) &&
            payload is not null)
        {
            var daysLeft = payload.ExpiresAt.DayNumber - currentServerDate.DayNumber;
            if (daysLeft >= 0)
            {
                return new LicenseEvaluation
                {
                    Status = "LICENSED",
                    IsAccessAllowed = true,
                    DaysRemaining = daysLeft,
                    TrialDays = license.TrialDays,
                    LicensedTo = payload.CustomerName,
                    ExpiresAt = payload.ExpiresAt,
                    BannerMessage = $"Licensed to {payload.CustomerName} — Valid until {payload.ExpiresAt:dd-MM-yyyy} ({daysLeft} day(s) remaining)"
                };
            }

            return new LicenseEvaluation
            {
                Status = "EXPIRED",
                IsAccessAllowed = false,
                DaysRemaining = 0,
                TrialDays = license.TrialDays,
                LicensedTo = payload.CustomerName,
                ExpiresAt = payload.ExpiresAt,
                BannerMessage = $"License for {payload.CustomerName} expired on {payload.ExpiresAt:dd-MM-yyyy}. Please enter a renewal key."
            };
        }

        var trialDaysLeft = license.TrialEndsAt.DayNumber - currentServerDate.DayNumber;
        if (trialDaysLeft >= 0)
        {
            return new LicenseEvaluation
            {
                Status = "TRIAL",
                IsAccessAllowed = true,
                DaysRemaining = trialDaysLeft,
                TrialDays = license.TrialDays,
                ExpiresAt = license.TrialEndsAt,
                BannerMessage = $"{license.TrialDays}-Day Trial Active — {trialDaysLeft} day(s) remaining (Ends {license.TrialEndsAt:dd-MM-yyyy})"
            };
        }

        return new LicenseEvaluation
        {
            Status = "EXPIRED",
            IsAccessAllowed = false,
            DaysRemaining = 0,
            TrialDays = license.TrialDays,
            ExpiresAt = license.TrialEndsAt,
            BannerMessage = $"{license.TrialDays}-Day Trial expired on {license.TrialEndsAt:dd-MM-yyyy}. Please activate with a valid License Key."
        };
    }

    public static string Base64UrlEncode(byte[] data)
        => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static byte[] Base64UrlDecode(string text)
    {
        var padded = text.Replace('-', '+').Replace('_', '/');
        var mod = padded.Length % 4;
        if (mod == 2) padded += "==";
        else if (mod == 3) padded += "=";
        return Convert.FromBase64String(padded);
    }
}

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LoanManagement.Domain.Licensing;

namespace LoanManagement.LicenseKeyGen;

public static class LicenseSigner
{
    // Vendor-only ECDSA P-256 Private Key (PKCS#8 Base64). Do NOT distribute this console app to end clients.
    private const string PrivateKeyBase64 =
        "MIGHAgEAMBMGByqGSM49AgEGCCqGSM49AwEHBG0wawIBAQQgiP1qAReLE5yHQUnQOByjf2wscUW6cCf1Unmnidc4HGuhRANCAATaAUYs7wgvXdOcF/H1z8zceAiXZmZ1nsTszaC7TQCBCe2SAjva9SjlEJ56zCORJHMDwnGNQ96JXy4EtQUPzBcc";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static (string Key, LicensePayload Payload) CreateLicense(string customerName, int years = 1, DateOnly? issuedOn = null)
    {
        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new ArgumentException("Customer name is required.", nameof(customerName));
        }

        if (years <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(years), "Years must be at least 1.");
        }

        var issued = issuedOn ?? DateOnly.FromDateTime(DateTime.Today);
        var expires = issued.AddYears(years);

        var payload = new LicensePayload
        {
            Version = 1,
            LicenseId = $"LIC-{issued:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            CustomerName = customerName.Trim(),
            Plan = years == 1 ? "ANNUAL_1Y" : $"ANNUAL_{years}Y",
            IssuedAt = issued,
            ExpiresAt = expires
        };

        return (SignPayload(payload), payload);
    }

    public static (string RenewedKey, LicensePayload Payload) RenewLicense(string existingKey, int additionalYears = 1, DateOnly? today = null)
    {
        if (!LicenseCrypto.TryVerifyAndParse(existingKey, out var existing, out var error) || existing is null)
        {
            throw new InvalidOperationException($"Cannot renew invalid license key: {error}");
        }

        if (additionalYears <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(additionalYears), "Additional years must be at least 1.");
        }

        var current = today ?? DateOnly.FromDateTime(DateTime.Today);
        var baseDate = existing.ExpiresAt > current ? existing.ExpiresAt : current;
        var newExpiry = baseDate.AddYears(additionalYears);

        var renewed = new LicensePayload
        {
            Version = 1,
            LicenseId = $"LIC-{current:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            CustomerName = existing.CustomerName,
            Plan = additionalYears == 1 ? "RENEWAL_1Y" : $"RENEWAL_{additionalYears}Y",
            IssuedAt = current,
            ExpiresAt = newExpiry
        };

        return (SignPayload(renewed), renewed);
    }

    private static string SignPayload(LicensePayload payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        var payloadBytes = Encoding.UTF8.GetBytes(json);

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportPkcs8PrivateKey(Convert.FromBase64String(PrivateKeyBase64), out _);
        var sigBytes = ecdsa.SignData(payloadBytes, HashAlgorithmName.SHA256);

        return $"{LicenseCrypto.TokenPrefix}.{LicenseCrypto.Base64UrlEncode(payloadBytes)}.{LicenseCrypto.Base64UrlEncode(sigBytes)}";
    }
}

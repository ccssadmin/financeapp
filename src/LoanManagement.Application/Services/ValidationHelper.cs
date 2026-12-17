using System.Text.RegularExpressions;

namespace LoanManagement.Application.Services;

internal static partial class ValidationHelper
{
    [GeneratedRegex(@"^\d{10}$")]
    private static partial Regex MobileRegex();

    public static void ValidateOptionalMobile(string? mobile, string fieldLabel)
    {
        if (string.IsNullOrWhiteSpace(mobile))
        {
            return;
        }

        if (!MobileRegex().IsMatch(mobile.Trim()))
        {
            throw new AppValidationException($"{fieldLabel} must be exactly 10 digits.");
        }
    }

    public static void ValidateOptionalAge(int? age, string fieldLabel)
    {
        if (age is < 0 or > 150)
        {
            throw new AppValidationException($"{fieldLabel} must be between 0 and 150.");
        }
    }

    public static void ValidateOptionalDateOfBirth(DateOnly? dob)
    {
        if (!dob.HasValue)
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (dob.Value > today)
        {
            throw new AppValidationException("Date of Birth cannot be in the future.");
        }

        if (dob.Value < today.AddYears(-150))
        {
            throw new AppValidationException("Date of Birth is out of valid range.");
        }
    }

    public static void ValidateMaxTwoDecimals(decimal value, string fieldLabel)
    {
        if (decimal.Round(value, 2, MidpointRounding.AwayFromZero) != value)
        {
            throw new AppValidationException($"{fieldLabel} accepts up to 2 decimal places only.");
        }
    }
}

namespace LoanManagement.Domain.Entities;

public sealed class CompanyProfile
{
    public long Id { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string? Tagline { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Pincode { get; set; }
    public string? Phone { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? TinNumber { get; set; }
    public string? PanNumber { get; set; }
    public string? GstinNumber { get; set; }
    public string? RegistrationNumber { get; set; }
    public DateOnly? FinancialYearStart { get; set; }
    public string? LogoPath { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public string UpdatedBy { get; set; } = "SYSTEM";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

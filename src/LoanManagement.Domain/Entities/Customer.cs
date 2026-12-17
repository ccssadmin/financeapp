namespace LoanManagement.Domain.Entities;

public sealed class Customer
{
    public long Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }
    public int? Age { get; set; }
    public string? FatherHusband { get; set; }
    public string? Mobile1 { get; set; }
    public string? Mobile2 { get; set; }
    public string? TempAddress { get; set; }
    public string PermanentAddress { get; set; } = string.Empty;
    public string? PhotoPath { get; set; }
    public string? Doc1Path { get; set; }
    public string? Doc2Path { get; set; }
    public string? Doc3Path { get; set; }
    public long? NomineeId { get; set; }
    public string NomineeName { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

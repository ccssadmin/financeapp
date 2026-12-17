namespace LoanManagement.Domain.Entities;

public sealed class Nominee
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? Age { get; set; }
    public string? FatherHusband { get; set; }
    public string? Mobile { get; set; }
    public string Address { get; set; } = string.Empty;
    public string? PhotoPath { get; set; }
    public string? Doc1Path { get; set; }
    public string? Remarks { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

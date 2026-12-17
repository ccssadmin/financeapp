namespace LoanManagement.Domain.Entities;

public sealed class Plan
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal? Roi { get; set; }
    public int? Duration { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

namespace KargonomiDesktop.Models;

public sealed record Warehouse
{
    public required long Id { get; init; }
    public required string Name { get; init; }
    public bool IsMain { get; init; }
    public string? ContactName { get; init; }
    public string? ContactPhone { get; init; }
    public string? State { get; init; }
    public string? City { get; init; }
    public string? Address { get; init; }
    public string? TaxNumber { get; init; }
    public string? TaxPlace { get; init; }
}

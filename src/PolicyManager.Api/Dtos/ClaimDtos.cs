using System.ComponentModel.DataAnnotations;
using PolicyManager.Api.Domain;

namespace PolicyManager.Api.Dtos;

public record CreateClaimRequest
{
    public DateOnly IncidentDate { get; init; }

    [Required, StringLength(1000)]
    public string Description { get; init; } = string.Empty;

    [Range(0.01, 10_000_000_000)]
    public decimal Amount { get; init; }
}

public record RejectClaimRequest
{
    [Required, StringLength(500)]
    public string Note { get; init; } = string.Empty;
}

public record ClaimDto(
    int Id,
    int PolicyId,
    DateOnly IncidentDate,
    string Description,
    decimal Amount,
    ClaimStatus Status,
    DateTime ReportedAt,
    DateTime? ResolvedAt,
    string? ResolutionNote)
{
    public static ClaimDto From(Claim c) =>
        new(c.Id, c.PolicyId, c.IncidentDate, c.Description, c.Amount, c.Status, c.ReportedAt, c.ResolvedAt, c.ResolutionNote);
}

using PolicyManager.Api.Common;

namespace PolicyManager.Api.Domain;

public class Claim
{
    public int Id { get; set; }
    public int PolicyId { get; set; }
    public Policy Policy { get; set; } = null!;
    public DateOnly IncidentDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Open;
    public DateTime ReportedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolutionNote { get; set; }

    public void Approve(DateTime now)
    {
        EnsureOpen();
        Status = ClaimStatus.Approved;
        ResolvedAt = now;
    }

    public void Reject(string note, DateTime now)
    {
        EnsureOpen();
        Status = ClaimStatus.Rejected;
        ResolvedAt = now;
        ResolutionNote = note;
    }

    private void EnsureOpen()
    {
        if (Status != ClaimStatus.Open)
            throw new BusinessRuleException($"The claim was already resolved ({Status}).");
    }
}

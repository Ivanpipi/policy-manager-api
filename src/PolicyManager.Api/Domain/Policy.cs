using PolicyManager.Api.Common;

namespace PolicyManager.Api.Domain;

public class Policy
{
    public int Id { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public ProductType ProductType { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Premium { get; set; }
    public decimal SumInsured { get; set; }
    public PolicyStatus Status { get; set; } = PolicyStatus.Draft;
    public DateTime CreatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public List<Claim> Claims { get; set; } = [];

    public bool Covers(DateOnly date) => date >= StartDate && date <= EndDate;

    public decimal AvailableCoverage() =>
        SumInsured - Claims.Where(c => c.Status != ClaimStatus.Rejected).Sum(c => c.Amount);

    public void Activate(DateOnly today)
    {
        if (Status != PolicyStatus.Draft)
            throw new BusinessRuleException($"Only draft policies can be activated. Current status: {Status}.");

        if (EndDate < today)
            throw new BusinessRuleException("The policy cannot be activated because its end date has already passed.");

        Status = PolicyStatus.Active;
    }

    public void Cancel(string reason, DateTime now)
    {
        if (Status != PolicyStatus.Active)
            throw new BusinessRuleException($"Only active policies can be cancelled. Current status: {Status}.");

        Status = PolicyStatus.Cancelled;
        CancelledAt = now;
        CancellationReason = reason;
    }
}

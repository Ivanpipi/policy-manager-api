using Microsoft.EntityFrameworkCore;
using PolicyManager.Api.Common;
using PolicyManager.Api.Data;
using PolicyManager.Api.Domain;
using PolicyManager.Api.Dtos;

namespace PolicyManager.Api.Services;

public interface IClaimService
{
    Task<ClaimDto> CreateAsync(int policyId, CreateClaimRequest request, CancellationToken ct);
    Task<IReadOnlyList<ClaimDto>> ListByPolicyAsync(int policyId, CancellationToken ct);
    Task<ClaimDto> ApproveAsync(int claimId, CancellationToken ct);
    Task<ClaimDto> RejectAsync(int claimId, string note, CancellationToken ct);
}

public class ClaimService(AppDbContext db, TimeProvider clock) : IClaimService
{
    public async Task<ClaimDto> CreateAsync(int policyId, CreateClaimRequest request, CancellationToken ct)
    {
        var policy = await db.Policies
                         .Include(p => p.Claims)
                         .FirstOrDefaultAsync(p => p.Id == policyId, ct)
                     ?? throw new NotFoundException($"Policy {policyId} not found.");

        var now = clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);

        if (policy.Status != PolicyStatus.Active)
            throw new BusinessRuleException("Claims can only be filed against active policies.");

        if (request.IncidentDate > today)
            throw new BusinessRuleException("The incident date cannot be in the future.");

        if (!policy.Covers(request.IncidentDate))
            throw new BusinessRuleException("The incident date is outside the policy coverage period.");

        var available = policy.AvailableCoverage();
        if (request.Amount > available)
            throw new BusinessRuleException($"The claimed amount exceeds the available coverage ({available:N2}).");

        var claim = new Claim
        {
            IncidentDate = request.IncidentDate,
            Description = request.Description.Trim(),
            Amount = request.Amount,
            ReportedAt = now
        };

        policy.Claims.Add(claim);
        await db.SaveChangesAsync(ct);

        return ClaimDto.From(claim);
    }

    public async Task<IReadOnlyList<ClaimDto>> ListByPolicyAsync(int policyId, CancellationToken ct)
    {
        if (!await db.Policies.AnyAsync(p => p.Id == policyId, ct))
            throw new NotFoundException($"Policy {policyId} not found.");

        var claims = await db.Claims
            .AsNoTracking()
            .Where(c => c.PolicyId == policyId)
            .OrderByDescending(c => c.ReportedAt)
            .ToListAsync(ct);

        return claims.Select(ClaimDto.From).ToList();
    }

    public async Task<ClaimDto> ApproveAsync(int claimId, CancellationToken ct)
    {
        var claim = await FindAsync(claimId, ct);
        claim.Approve(clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);

        return ClaimDto.From(claim);
    }

    public async Task<ClaimDto> RejectAsync(int claimId, string note, CancellationToken ct)
    {
        var claim = await FindAsync(claimId, ct);
        claim.Reject(note.Trim(), clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);

        return ClaimDto.From(claim);
    }

    private async Task<Claim> FindAsync(int id, CancellationToken ct) =>
        await db.Claims.FirstOrDefaultAsync(c => c.Id == id, ct)
        ?? throw new NotFoundException($"Claim {id} not found.");
}

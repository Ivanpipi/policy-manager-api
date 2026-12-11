using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PolicyManager.Api.Common;
using PolicyManager.Api.Data;
using PolicyManager.Api.Domain;
using PolicyManager.Api.Dtos;

namespace PolicyManager.Api.Services;

public interface IPolicyService
{
    Task<PolicyDto> CreateAsync(CreatePolicyRequest request, CancellationToken ct);
    Task<PolicyDto> GetByIdAsync(int id, CancellationToken ct);
    Task<PagedResult<PolicyDto>> SearchAsync(PolicySearchQuery query, CancellationToken ct);
    Task<PolicyDto> ActivateAsync(int id, CancellationToken ct);
    Task<PolicyDto> CancelAsync(int id, string reason, CancellationToken ct);
}

public class PolicyService(AppDbContext db, TimeProvider clock) : IPolicyService
{
    private static readonly Expression<Func<Policy, PolicyDto>> ToDto = p => new PolicyDto(
        p.Id,
        p.PolicyNumber,
        p.CustomerId,
        p.Customer.FullName,
        p.ProductType,
        p.StartDate,
        p.EndDate,
        p.Premium,
        p.SumInsured,
        p.Status,
        p.SumInsured - p.Claims.Where(c => c.Status != ClaimStatus.Rejected).Sum(c => c.Amount));

    public async Task<PolicyDto> CreateAsync(CreatePolicyRequest request, CancellationToken ct)
    {
        if (request.EndDate <= request.StartDate)
            throw new BusinessRuleException("End date must be after start date.");

        if (request.EndDate > request.StartDate.AddYears(1))
            throw new BusinessRuleException("A policy cannot last longer than one year.");

        if (!await db.Customers.AnyAsync(c => c.Id == request.CustomerId, ct))
            throw new NotFoundException($"Customer {request.CustomerId} not found.");

        var policy = new Policy
        {
            PolicyNumber = $"TMP-{Guid.NewGuid():N}"[..20],
            CustomerId = request.CustomerId,
            ProductType = request.ProductType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Premium = request.Premium,
            SumInsured = request.SumInsured,
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };

        db.Policies.Add(policy);
        await db.SaveChangesAsync(ct);

        // The number uses the generated Id, so it can only be set after the first insert.
        policy.PolicyNumber = $"POL-{policy.StartDate.Year}-{policy.Id:D6}";
        await db.SaveChangesAsync(ct);

        return await GetByIdAsync(policy.Id, ct);
    }

    public async Task<PolicyDto> GetByIdAsync(int id, CancellationToken ct)
    {
        return await db.Policies
                   .AsNoTracking()
                   .Where(p => p.Id == id)
                   .Select(ToDto)
                   .FirstOrDefaultAsync(ct)
               ?? throw new NotFoundException($"Policy {id} not found.");
    }

    public async Task<PagedResult<PolicyDto>> SearchAsync(PolicySearchQuery q, CancellationToken ct)
    {
        var query = db.Policies.AsNoTracking();

        if (q.CustomerId.HasValue)
            query = query.Where(p => p.CustomerId == q.CustomerId.Value);

        if (q.Status.HasValue)
            query = query.Where(p => p.Status == q.Status.Value);

        if (q.ProductType.HasValue)
            query = query.Where(p => p.ProductType == q.ProductType.Value);

        if (q.StartFrom.HasValue)
            query = query.Where(p => p.StartDate >= q.StartFrom.Value);

        if (q.StartTo.HasValue)
            query = query.Where(p => p.StartDate <= q.StartTo.Value);

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(p => p.StartDate)
            .ThenByDescending(p => p.Id)
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(ToDto)
            .ToListAsync(ct);

        return new PagedResult<PolicyDto>(items, q.Page, q.PageSize, total);
    }

    public async Task<PolicyDto> ActivateAsync(int id, CancellationToken ct)
    {
        var policy = await FindAsync(id, ct);
        policy.Activate(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime));
        await db.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task<PolicyDto> CancelAsync(int id, string reason, CancellationToken ct)
    {
        var policy = await FindAsync(id, ct);
        policy.Cancel(reason.Trim(), clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    private async Task<Policy> FindAsync(int id, CancellationToken ct) =>
        await db.Policies.FirstOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new NotFoundException($"Policy {id} not found.");
}

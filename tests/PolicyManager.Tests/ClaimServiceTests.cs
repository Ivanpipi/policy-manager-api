using PolicyManager.Api.Common;
using PolicyManager.Api.Data;
using PolicyManager.Api.Domain;
using PolicyManager.Api.Dtos;
using PolicyManager.Api.Services;

namespace PolicyManager.Tests;

public class ClaimServiceTests
{
    private static readonly DateTimeOffset Now = new(2025, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _db = TestDb.Create();
    private readonly ClaimService _service;

    public ClaimServiceTests()
    {
        _service = new ClaimService(_db, new FixedClock(Now));
    }

    private Policy AddPolicy(PolicyStatus status, decimal sumInsured = 100_000m)
    {
        var policy = new Policy
        {
            PolicyNumber = $"POL-TEST-{Guid.NewGuid():N}"[..20],
            Customer = new Customer
            {
                FullName = "Ana López",
                DocumentNumber = Guid.NewGuid().ToString("N")[..8],
                Email = "ana@example.com"
            },
            ProductType = ProductType.Home,
            StartDate = new DateOnly(2025, 1, 1),
            EndDate = new DateOnly(2025, 12, 31),
            Premium = 1_000m,
            SumInsured = sumInsured,
            Status = status
        };

        _db.Policies.Add(policy);
        _db.SaveChanges();
        return policy;
    }

    private static CreateClaimRequest Request(decimal amount, DateOnly? incidentDate = null) => new()
    {
        IncidentDate = incidentDate ?? new DateOnly(2025, 5, 20),
        Description = "Water damage in kitchen",
        Amount = amount
    };

    [Fact]
    public async Task Create_ValidClaim_IsOpen()
    {
        var policy = AddPolicy(PolicyStatus.Active);

        var claim = await _service.CreateAsync(policy.Id, Request(20_000m), CancellationToken.None);

        Assert.Equal(ClaimStatus.Open, claim.Status);
        Assert.Equal(policy.Id, claim.PolicyId);
    }

    [Fact]
    public async Task Create_OnDraftPolicy_Throws()
    {
        var policy = AddPolicy(PolicyStatus.Draft);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(policy.Id, Request(1_000m), CancellationToken.None));
    }

    [Fact]
    public async Task Create_IncidentInTheFuture_Throws()
    {
        var policy = AddPolicy(PolicyStatus.Active);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(policy.Id, Request(1_000m, new DateOnly(2025, 7, 1)), CancellationToken.None));
    }

    [Fact]
    public async Task Create_IncidentBeforeCoverageStarts_Throws()
    {
        var policy = AddPolicy(PolicyStatus.Active);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(policy.Id, Request(1_000m, new DateOnly(2024, 12, 15)), CancellationToken.None));
    }

    [Fact]
    public async Task Create_AmountAboveAvailableCoverage_Throws()
    {
        var policy = AddPolicy(PolicyStatus.Active, sumInsured: 100_000m);
        var first = await _service.CreateAsync(policy.Id, Request(80_000m), CancellationToken.None);
        await _service.ApproveAsync(first.Id, CancellationToken.None);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(policy.Id, Request(30_000m), CancellationToken.None));
    }

    [Fact]
    public async Task Create_RejectedClaimsDoNotConsumeCoverage()
    {
        var policy = AddPolicy(PolicyStatus.Active, sumInsured: 100_000m);
        var first = await _service.CreateAsync(policy.Id, Request(90_000m), CancellationToken.None);
        await _service.RejectAsync(first.Id, "Not covered", CancellationToken.None);

        var second = await _service.CreateAsync(policy.Id, Request(90_000m), CancellationToken.None);

        Assert.Equal(ClaimStatus.Open, second.Status);
    }

    [Fact]
    public async Task Approve_AlreadyResolvedClaim_Throws()
    {
        var policy = AddPolicy(PolicyStatus.Active);
        var claim = await _service.CreateAsync(policy.Id, Request(5_000m), CancellationToken.None);
        await _service.ApproveAsync(claim.Id, CancellationToken.None);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ApproveAsync(claim.Id, CancellationToken.None));
    }
}

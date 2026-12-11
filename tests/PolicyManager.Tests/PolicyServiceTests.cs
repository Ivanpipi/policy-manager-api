using PolicyManager.Api.Common;
using PolicyManager.Api.Data;
using PolicyManager.Api.Domain;
using PolicyManager.Api.Dtos;
using PolicyManager.Api.Services;

namespace PolicyManager.Tests;

public class PolicyServiceTests
{
    private static readonly DateTimeOffset Now = new(2025, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _db = TestDb.Create();
    private readonly PolicyService _service;
    private readonly Customer _customer;

    public PolicyServiceTests()
    {
        _customer = new Customer
        {
            FullName = "Juan Pérez",
            DocumentNumber = "30111222",
            Email = "juan@example.com",
            CreatedAt = Now.UtcDateTime
        };
        _db.Customers.Add(_customer);
        _db.SaveChanges();

        _service = new PolicyService(_db, new FixedClock(Now));
    }

    private CreatePolicyRequest ValidRequest() => new()
    {
        CustomerId = _customer.Id,
        ProductType = ProductType.Auto,
        StartDate = new DateOnly(2025, 6, 1),
        EndDate = new DateOnly(2026, 5, 31),
        Premium = 25_000m,
        SumInsured = 5_000_000m
    };

    [Fact]
    public async Task Create_ValidRequest_CreatesDraftPolicyWithNumber()
    {
        var result = await _service.CreateAsync(ValidRequest(), CancellationToken.None);

        Assert.Equal(PolicyStatus.Draft, result.Status);
        Assert.Equal($"POL-2025-{result.Id:D6}", result.PolicyNumber);
        Assert.Equal(5_000_000m, result.AvailableCoverage);
    }

    [Fact]
    public async Task Create_EndDateBeforeStartDate_Throws()
    {
        var request = ValidRequest() with { EndDate = new DateOnly(2025, 5, 1) };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task Create_LongerThanOneYear_Throws()
    {
        var request = ValidRequest() with { EndDate = new DateOnly(2026, 6, 2) };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task Create_UnknownCustomer_ThrowsNotFound()
    {
        var request = ValidRequest() with { CustomerId = 999 };

        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task Activate_DraftPolicy_BecomesActive()
    {
        var created = await _service.CreateAsync(ValidRequest(), CancellationToken.None);

        var result = await _service.ActivateAsync(created.Id, CancellationToken.None);

        Assert.Equal(PolicyStatus.Active, result.Status);
    }

    [Fact]
    public async Task Activate_AlreadyActive_Throws()
    {
        var created = await _service.CreateAsync(ValidRequest(), CancellationToken.None);
        await _service.ActivateAsync(created.Id, CancellationToken.None);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ActivateAsync(created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Cancel_DraftPolicy_Throws()
    {
        var created = await _service.CreateAsync(ValidRequest(), CancellationToken.None);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CancelAsync(created.Id, "Customer request", CancellationToken.None));
    }

    [Fact]
    public async Task Search_ByStatus_ReturnsOnlyMatchingPolicies()
    {
        var first = await _service.CreateAsync(ValidRequest(), CancellationToken.None);
        await _service.CreateAsync(ValidRequest(), CancellationToken.None);
        await _service.ActivateAsync(first.Id, CancellationToken.None);

        var result = await _service.SearchAsync(new PolicySearchQuery { Status = PolicyStatus.Active }, CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal(first.Id, result.Items.Single().Id);
    }
}

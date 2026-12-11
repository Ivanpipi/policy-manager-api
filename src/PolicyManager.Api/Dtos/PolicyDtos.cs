using System.ComponentModel.DataAnnotations;
using PolicyManager.Api.Domain;

namespace PolicyManager.Api.Dtos;

public record CreatePolicyRequest
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; init; }

    public ProductType ProductType { get; init; }

    public DateOnly StartDate { get; init; }

    public DateOnly EndDate { get; init; }

    [Range(0.01, 100_000_000)]
    public decimal Premium { get; init; }

    [Range(0.01, 10_000_000_000)]
    public decimal SumInsured { get; init; }
}

public record CancelPolicyRequest
{
    [Required, StringLength(500)]
    public string Reason { get; init; } = string.Empty;
}

public class PolicySearchQuery
{
    public int? CustomerId { get; set; }
    public PolicyStatus? Status { get; set; }
    public ProductType? ProductType { get; set; }
    public DateOnly? StartFrom { get; set; }
    public DateOnly? StartTo { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}

public record PolicyDto(
    int Id,
    string PolicyNumber,
    int CustomerId,
    string CustomerName,
    ProductType ProductType,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal Premium,
    decimal SumInsured,
    PolicyStatus Status,
    decimal AvailableCoverage);

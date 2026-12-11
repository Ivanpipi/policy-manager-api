using System.ComponentModel.DataAnnotations;
using PolicyManager.Api.Domain;

namespace PolicyManager.Api.Dtos;

public record CreateCustomerRequest
{
    [Required, StringLength(150)]
    public string FullName { get; init; } = string.Empty;

    [Required, StringLength(20)]
    public string DocumentNumber { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; init; } = string.Empty;
}

public record CustomerDto(int Id, string FullName, string DocumentNumber, string Email, DateTime CreatedAt)
{
    public static CustomerDto From(Customer c) => new(c.Id, c.FullName, c.DocumentNumber, c.Email, c.CreatedAt);
}

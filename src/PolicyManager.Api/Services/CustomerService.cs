using Microsoft.EntityFrameworkCore;
using PolicyManager.Api.Common;
using PolicyManager.Api.Data;
using PolicyManager.Api.Domain;
using PolicyManager.Api.Dtos;

namespace PolicyManager.Api.Services;

public interface ICustomerService
{
    Task<CustomerDto> CreateAsync(CreateCustomerRequest request, CancellationToken ct);
    Task<CustomerDto> GetByIdAsync(int id, CancellationToken ct);
    Task<PagedResult<CustomerDto>> SearchAsync(string? term, int page, int pageSize, CancellationToken ct);
}

public class CustomerService(AppDbContext db, TimeProvider clock) : ICustomerService
{
    public async Task<CustomerDto> CreateAsync(CreateCustomerRequest request, CancellationToken ct)
    {
        var document = request.DocumentNumber.Trim();

        if (await db.Customers.AnyAsync(c => c.DocumentNumber == document, ct))
            throw new BusinessRuleException($"A customer with document {document} already exists.");

        var customer = new Customer
        {
            FullName = request.FullName.Trim(),
            DocumentNumber = document,
            Email = request.Email.Trim().ToLowerInvariant(),
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };

        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);

        return CustomerDto.From(customer);
    }

    public async Task<CustomerDto> GetByIdAsync(int id, CancellationToken ct)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct)
                       ?? throw new NotFoundException($"Customer {id} not found.");

        return CustomerDto.From(customer);
    }

    public async Task<PagedResult<CustomerDto>> SearchAsync(string? term, int page, int pageSize, CancellationToken ct)
    {
        var query = db.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(term))
        {
            var value = term.Trim();
            query = query.Where(c => c.FullName.Contains(value) || c.DocumentNumber.StartsWith(value));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(c => c.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CustomerDto(c.Id, c.FullName, c.DocumentNumber, c.Email, c.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<CustomerDto>(items, page, pageSize, total);
    }
}

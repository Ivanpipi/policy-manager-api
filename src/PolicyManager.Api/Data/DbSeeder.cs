using Microsoft.EntityFrameworkCore;
using PolicyManager.Api.Domain;

namespace PolicyManager.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Customers.AnyAsync())
            return;

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);

        var maria = new Customer { FullName = "María González", DocumentNumber = "28456123", Email = "maria.gonzalez@example.com", CreatedAt = now };
        var carlos = new Customer { FullName = "Carlos Fernández", DocumentNumber = "33987654", Email = "carlos.fernandez@example.com", CreatedAt = now };

        var policies = new List<Policy>
        {
            new()
            {
                Customer = maria, ProductType = ProductType.Auto, Status = PolicyStatus.Active,
                StartDate = today.AddMonths(-2), EndDate = today.AddMonths(10),
                Premium = 45_000m, SumInsured = 12_000_000m, CreatedAt = now
            },
            new()
            {
                Customer = maria, ProductType = ProductType.Home, Status = PolicyStatus.Draft,
                StartDate = today, EndDate = today.AddYears(1),
                Premium = 18_500m, SumInsured = 30_000_000m, CreatedAt = now
            },
            new()
            {
                Customer = carlos, ProductType = ProductType.Life, Status = PolicyStatus.Active,
                StartDate = today.AddMonths(-6), EndDate = today.AddMonths(6),
                Premium = 9_800m, SumInsured = 50_000_000m, CreatedAt = now
            }
        };

        foreach (var policy in policies)
            policy.PolicyNumber = $"TMP-{Guid.NewGuid():N}"[..20];

        db.Policies.AddRange(policies);
        await db.SaveChangesAsync();

        foreach (var policy in policies)
            policy.PolicyNumber = $"POL-{policy.StartDate.Year}-{policy.Id:D6}";

        await db.SaveChangesAsync();
    }
}

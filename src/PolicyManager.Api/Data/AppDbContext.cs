using Microsoft.EntityFrameworkCore;
using PolicyManager.Api.Domain;

namespace PolicyManager.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Claim> Claims => Set<Claim>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            e.Property(x => x.DocumentNumber).HasMaxLength(20).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.HasIndex(x => x.DocumentNumber).IsUnique();
        });

        modelBuilder.Entity<Policy>(e =>
        {
            e.Property(x => x.PolicyNumber).HasMaxLength(20).IsRequired();
            e.Property(x => x.Premium).HasPrecision(18, 2);
            e.Property(x => x.SumInsured).HasPrecision(18, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ProductType).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CancellationReason).HasMaxLength(500);
            e.Property(x => x.RowVersion).IsRowVersion();

            e.HasIndex(x => x.PolicyNumber).IsUnique();
            e.HasIndex(x => new { x.CustomerId, x.Status });
            e.HasIndex(x => x.StartDate);

            e.HasOne(x => x.Customer)
                .WithMany(c => c.Policies)
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Claim>(e =>
        {
            e.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ResolutionNote).HasMaxLength(500);

            e.HasIndex(x => new { x.PolicyId, x.Status });

            e.HasOne(x => x.Policy)
                .WithMany(p => p.Claims)
                .HasForeignKey(x => x.PolicyId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

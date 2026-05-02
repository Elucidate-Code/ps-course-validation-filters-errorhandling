using ErrorHandlingDemo.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace ErrorHandlingDemo.Server.Data;

public class GlobomanticsDbContext : DbContext
{
    public GlobomanticsDbContext(DbContextOptions<GlobomanticsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProductName).HasMaxLength(100);
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.UserId).HasMaxLength(255);
            entity.Property(e => e.Status).HasMaxLength(50);
        });
    }
}

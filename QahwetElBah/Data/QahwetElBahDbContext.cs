using Microsoft.EntityFrameworkCore;
using QahwetElBah.Models;

namespace QahwetElBah.Data;

public class QahwetElBahDbContext(DbContextOptions<QahwetElBahDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        modelBuilder.Entity<MenuItem>().Property(x => x.Name).HasMaxLength(150).IsRequired();
        modelBuilder.Entity<MenuItem>().Property(x => x.Description).HasMaxLength(200);
        modelBuilder.Entity<MenuItem>().Property(x => x.Price).HasPrecision(10, 2);
        modelBuilder.Entity<MenuItem>().Property(x => x.ImageUrl).HasMaxLength(500);
        modelBuilder.Entity<Order>().Property(x => x.CustomerName).HasMaxLength(60).IsRequired();
        modelBuilder.Entity<Order>().Property(x => x.Status).IsConcurrencyToken();
        modelBuilder.Entity<Order>().HasIndex(x => x.CreatedAt);
        modelBuilder.Entity<OrderItem>().Property(x => x.UnitPrice).HasPrecision(10, 2);
        modelBuilder.Entity<OrderItem>()
            .HasOne(x => x.MenuItem).WithMany().HasForeignKey(x => x.MenuItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

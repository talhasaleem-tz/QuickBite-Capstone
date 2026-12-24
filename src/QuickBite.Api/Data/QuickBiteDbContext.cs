using Microsoft.EntityFrameworkCore;
using QuickBite.Api.Entities;

namespace QuickBite.Api.Data;

public class QuickBiteDbContext(DbContextOptions<QuickBiteDbContext> options) : DbContext(options)
{
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<Dish> Dishes => Set<Dish>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Restaurant>(e =>
        {
            e.Property(r => r.Name).HasMaxLength(100).IsRequired();
            e.Property(r => r.City).HasMaxLength(100).IsRequired();
            e.HasIndex(r => r.City);
        });

        modelBuilder.Entity<Dish>(e =>
        {
            e.Property(d => d.Name).HasMaxLength(100).IsRequired();
            e.Property(d => d.Description).HasMaxLength(500);
            e.Property(d => d.Price).HasPrecision(10, 2);
            e.Property(d => d.Category).HasConversion<string>().HasMaxLength(20);

            // Dishes are never deleted (US-07 AC2), and a restaurant with dishes cannot be deleted.
            e.HasOne(d => d.Restaurant).WithMany(r => r.Dishes)
                .HasForeignKey(d => d.RestaurantId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Customer>(e =>
        {
            e.Property(c => c.FullName).HasMaxLength(100).IsRequired();
            e.Property(c => c.Email).HasMaxLength(254).IsRequired();
            e.Property(c => c.Phone).HasMaxLength(10).IsRequired();
            e.HasIndex(c => c.Email).IsUnique(); // emails are stored lower-case
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(o => o.Subtotal).HasPrecision(10, 2);
            e.Property(o => o.DeliveryFee).HasPrecision(10, 2);
            e.Property(o => o.Total).HasPrecision(10, 2);
            e.Property(o => o.CancellationReason).HasMaxLength(250);

            // Order history is permanent: the database refuses to delete a customer
            // or restaurant that still has orders (Restrict, not Cascade).
            e.HasOne(o => o.Customer).WithMany()
                .HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Restaurant).WithMany()
                .HasForeignKey(o => o.RestaurantId).OnDelete(DeleteBehavior.Restrict);

            e.HasMany(o => o.Items).WithOne()
                .HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(o => new { o.CustomerId, o.PlacedAt });
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.Property(i => i.DishName).HasMaxLength(100).IsRequired();
            e.Property(i => i.UnitPrice).HasPrecision(10, 2);
            e.Property(i => i.LineTotal).HasPrecision(10, 2);
            e.HasOne(i => i.Dish).WithMany()
                .HasForeignKey(i => i.DishId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

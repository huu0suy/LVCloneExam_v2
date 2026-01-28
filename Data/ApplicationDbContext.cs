using LVCloneExam.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<RegistrationAttempt> RegistrationAttempts => Set<RegistrationAttempt>();
    public DbSet<Coupon> Coupons => Set<Coupon>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Category>()
            .HasIndex(c => c.Slug)
            .IsUnique();

        builder.Entity<Product>()
            .HasIndex(p => p.Slug)
            .IsUnique();

        builder.Entity<Product>()
            .Property(p => p.Price)
            .HasConversion<double>();

        builder.Entity<Order>()
            .Property(o => o.Subtotal)
            .HasConversion<double>();

        builder.Entity<Order>()
            .Property(o => o.DiscountAmount)
            .HasConversion<double>();

        builder.Entity<Order>()
            .Property(o => o.ShippingFee)
            .HasConversion<double>();

        builder.Entity<Order>()
            .Property(o => o.Total)
            .HasConversion<double>();

        builder.Entity<Coupon>()
            .HasIndex(c => c.Code)
            .IsUnique();

        builder.Entity<Coupon>()
            .Property(c => c.Value)
            .HasConversion<double>();

        builder.Entity<Coupon>()
            .Property(c => c.MinSubtotal)
            .HasConversion<double?>();

        builder.Entity<Coupon>()
            .Property(c => c.MaxDiscount)
            .HasConversion<double?>();

        builder.Entity<OrderItem>()
            .Property(i => i.UnitPrice)
            .HasConversion<double>();

        builder.Entity<PaymentTransaction>()
            .Property(t => t.Amount)
            .HasConversion<double>();

        builder.Entity<Category>()
            .HasMany(c => c.Products)
            .WithOne(p => p.Category!)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Order>()
            .HasMany(o => o.Items)
            .WithOne(i => i.Order!)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Order>()
            .HasMany(o => o.StatusHistory)
            .WithOne(h => h.Order!)
            .HasForeignKey(h => h.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

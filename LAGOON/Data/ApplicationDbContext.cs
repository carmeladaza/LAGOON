using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using LAGOON.Models;

namespace LAGOON.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<MenuItem> MenuItems { get; set; }
        public DbSet<Stall> Stalls => Set<Stall>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<VendorApplication> VendorApplications => Set<VendorApplication>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Stall>()
                .HasIndex(s => s.OwnerUserId)
                .IsUnique();

            builder.Entity<Order>(entity =>
            {
                entity.HasIndex(o => o.ReferenceNumber).IsUnique();
                entity.HasOne(o => o.Customer)
                    .WithMany()
                    .HasForeignKey(o => o.CustomerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<VendorApplication>(entity =>
            {
                entity.Property(a => a.StallName).HasMaxLength(100);
                entity.Property(a => a.StallNumber).HasMaxLength(20);
                entity.Property(a => a.Category).HasMaxLength(50);
                entity.Property(a => a.Description).HasMaxLength(500);
                entity.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);

                entity.HasIndex(a => a.UserId).IsUnique();
                entity.HasIndex(a => a.Status);
                entity.HasOne(a => a.User)
                    .WithMany()
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
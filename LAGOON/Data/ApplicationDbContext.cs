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
        public DbSet<VendorApplication> VendorApplications { get; set; }
        public DbSet<MenuItem> MenuItems { get; set; }
        public DbSet<Stall> Stalls => Set<Stall>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Order>()
                .HasIndex(o => o.ReferenceNumber)
                .IsUnique();
        }
    }
}
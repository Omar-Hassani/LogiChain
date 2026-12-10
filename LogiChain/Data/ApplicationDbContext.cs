using LogiChain.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Company> Companies => Set<Company>();
        public DbSet<Warehouse> Warehouses => Set<Warehouse>();
        public DbSet<Shipment> Shipments => Set<Shipment>();
        public DbSet<ShipmentLog> ShipmentLogs => Set<ShipmentLog>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Shipment>(e =>
            {
                e.HasIndex(s => s.TrackingNumber).IsUnique();
                e.HasIndex(s => new { s.CompanyId, s.Status });
                e.HasIndex(s => s.Status);

                // Deleting a driver must not delete historic shipments
                e.HasOne(s => s.Driver)
                    .WithMany(u => u.DrivenShipments)
                    .HasForeignKey(s => s.DriverId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(s => s.Warehouse)
                    .WithMany(w => w.CurrentShipments)
                    .HasForeignKey(s => s.WarehouseId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(s => s.Company)
                    .WithMany(c => c.Shipments)
                    .HasForeignKey(s => s.CompanyId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.Property(s => s.Weight).HasPrecision(18, 2);
            });

            builder.Entity<Warehouse>(e =>
            {
                e.HasOne(w => w.Company)
                    .WithMany(c => c.Warehouses)
                    .HasForeignKey(w => w.CompanyId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.Property(w => w.MaxCapacity).HasPrecision(18, 2);
                e.Property(w => w.CurrentCapacity).HasPrecision(18, 2);
            });

            builder.Entity<ShipmentLog>(e =>
            {
                e.HasIndex(l => new { l.ShipmentId, l.Timestamp });
            });

            builder.Entity<ApplicationUser>(e =>
            {
                e.HasOne(u => u.Company)
                    .WithMany()
                    .HasForeignKey(u => u.CompanyId)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}

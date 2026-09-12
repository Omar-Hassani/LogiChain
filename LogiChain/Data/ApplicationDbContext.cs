using LogiChain.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Data
{
    // 💡 لاحظ هنا: قمنا بتمرير ApplicationUser ليعتمد النظام عليه في جداول الـ Identity
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // تسجيل جداول النظام بداخل قاعدة البيانات
        public DbSet<Company> Companies { get; set; }
        public DbSet<Warehouse> Warehouses { get; set; }
        public DbSet<Shipment> Shipments { get; set; }
        public DbSet<ShipmentLog> ShipmentLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // 1. إعداد العلاقات والقيود (Fluent API) لتفادي مشاكل الـ Cascade Delete المتداخلة

            // علاقة الشحنة بالسائق (ApplicationUser)
            builder.Entity<Shipment>()
                .HasOne(s => s.Driver)
                .WithMany(u => u.DrivenShipments)
                .HasForeignKey(s => s.DriverId)
                .OnDelete(DeleteBehavior.Restrict); // حماية: حذف السائق لا يحذف الشحنات المرتبطة به تاريخياً

            // علاقة الشحنة بالمستودع
            builder.Entity<Shipment>()
                .HasOne(s => s.Warehouse)
                .WithMany(w => w.CurrentShipments)
                .HasForeignKey(s => s.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            // علاقة المستودع بالشركة
            builder.Entity<Warehouse>()
                .HasOne(w => w.Company)
                .WithMany(c => c.Warehouses)
                .HasForeignKey(w => w.CompanyId)
                .OnDelete(DeleteBehavior.Cascade); // إذا حُذفت الشركة، تُحذف مستودعاتها تلقائياً

            // علاقة الشحنة بالشركة
            builder.Entity<Shipment>()
                .HasOne(s => s.Company)
                .WithMany(c => c.Shipments)
                .HasForeignKey(s => s.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);

            // 2. ضبط دقة البيانات المالية والمقاييس (Precision) في قاعدة البيانات
            builder.Entity<Warehouse>()
                .Property(w => w.MaxCapacity)
                .HasPrecision(18, 2);

            builder.Entity<Warehouse>()
                .Property(w => w.CurrentCapacity)
                .HasPrecision(18, 2);

            builder.Entity<Shipment>()
                .Property(s => s.Weight)
                .HasPrecision(18, 2);
        }
    }
}
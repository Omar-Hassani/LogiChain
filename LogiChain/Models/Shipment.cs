using LogiChain.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LogiChain.Models
{
    public class Shipment
    {
        [Key]
        public int Id { get; set; }

        // رقم التتبع الفريد للعملاء
        [Required]
        public string TrackingNumber { get; set; } = Guid.NewGuid().ToString().Substring(0, 8).ToUpper();

        [Required]
        [StringLength(100)]
        public string SenderName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string ReceiverName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string ReceiverEmail { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Weight { get; set; }

        [Required]
        public ShipmentStatus Status { get; set; } = ShipmentStatus.Created;

        public string? QrCodePath { get; set; } // مسار الـ QR المعين للشحنة

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? EstimatedDelivery { get; set; } // الوقت المتوقع للتسليم (سيفحصه الـ Background Worker)

        // --- العلاقات (Foreign Keys) ---

        [Required]
        public int CompanyId { get; set; }
        [ForeignKey("CompanyId")]
        public virtual Company? Company { get; set; }

        // المستودع المتواجدة فيه (يقبل Null إذا كانت الشحنة في الطريق مع السائق)
        public int? WarehouseId { get; set; }
        [ForeignKey("WarehouseId")]
        public virtual Warehouse? Warehouse { get; set; }

        // السائق المسؤول عن التوصيل (يقبل Null إذا كانت لا تزال مستقرة بالمستودع)
        public string? DriverId { get; set; }
        [ForeignKey("DriverId")]
        public virtual ApplicationUser? Driver { get; set; }

        // سجل تتبع الحركات اللحظي للشحنة
        public virtual ICollection<ShipmentLog> ShipmentLogs { get; set; } = new List<ShipmentLog>();
    }
}
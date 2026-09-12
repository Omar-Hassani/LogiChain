using LogiChain.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LogiChain.Models
{
    public class ShipmentLog
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ShipmentId { get; set; }
        [ForeignKey("ShipmentId")]
        public virtual Shipment? Shipment { get; set; }

        [Required]
        public ShipmentStatus StatusUpdated { get; set; }

        // الإحداثيات الجغرافية لموقع الشاحنة أثناء التحديث
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        public string Notes { get; set; } = string.Empty; // مثل: "تأخير بسبب الازدحام"

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
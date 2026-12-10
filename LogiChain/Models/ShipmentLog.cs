using LogiChain.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LogiChain.Models
{
    public class ShipmentLog
    {
        [Key]
        public int Id { get; set; }

        public int ShipmentId { get; set; }
        [ForeignKey(nameof(ShipmentId))]
        public virtual Shipment? Shipment { get; set; }

        public ShipmentStatus StatusUpdated { get; set; }

        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        [StringLength(500)]
        public string Notes { get; set; } = string.Empty;

        // Who made the change ("النظام" for automated entries)
        [StringLength(256)]
        public string? CreatedBy { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}

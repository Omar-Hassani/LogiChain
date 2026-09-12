using System.ComponentModel.DataAnnotations;

namespace LogiChain.Models
{
    public class Company
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string ApiKey { get; set; } = Guid.NewGuid().ToString(); // مفتاح فريد لتكامل الأنظمة مستقبلاً

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // العلاقات العكسية (Navigation Properties)
        public virtual ICollection<Warehouse> Warehouses { get; set; } = new List<Warehouse>();
        public virtual ICollection<Shipment> Shipments { get; set; } = new List<Shipment>();
    }
}
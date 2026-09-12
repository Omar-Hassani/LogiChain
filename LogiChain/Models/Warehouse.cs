using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LogiChain.Models
{
    public class Warehouse
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Address { get; set; } = string.Empty;

        // القدرة الاستيعابية القصوى (مثلاً بالطن)
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal MaxCapacity { get; set; }

        // الاستيعاب الحالي (يتعدل برمجياً عند دخول وخروج الشحنات)
        [Column(TypeName = "decimal(18,2)")]
        public decimal CurrentCapacity { get; set; }

        // ربط المستودع بالشركة
        [Required]
        public int CompanyId { get; set; }
        [ForeignKey("CompanyId")]
        public virtual Company? Company { get; set; }

        // الشحنات المتواجدة داخل هذا المستودع حالياً
        public virtual ICollection<Shipment> CurrentShipments { get; set; } = new List<Shipment>();
    }
}
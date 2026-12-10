using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LogiChain.Models
{
    public class Warehouse
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم المستودع مطلوب")]
        [StringLength(100, ErrorMessage = "الاسم يجب ألا يتجاوز 100 حرف")]
        [Display(Name = "اسم المستودع")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "العنوان مطلوب")]
        [StringLength(250, ErrorMessage = "العنوان يجب ألا يتجاوز 250 حرفاً")]
        [Display(Name = "العنوان")]
        public string Address { get; set; } = string.Empty;

        // Maximum capacity in kilograms
        [Range(1, 100_000_000, ErrorMessage = "السعة يجب أن تكون أكبر من صفر")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "السعة القصوى (كغ)")]
        public decimal MaxCapacity { get; set; }

        // Current load in kilograms: maintained by ShipmentService, never posted by forms
        [Column(TypeName = "decimal(18,2)")]
        public decimal CurrentCapacity { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "اختر الشركة المالكة")]
        [Display(Name = "الشركة")]
        public int CompanyId { get; set; }
        [ForeignKey(nameof(CompanyId))]
        public virtual Company? Company { get; set; }

        public virtual ICollection<Shipment> CurrentShipments { get; set; } = new List<Shipment>();

        [NotMapped]
        public int UtilizationPercent =>
            MaxCapacity <= 0 ? 0 : (int)Math.Min(100, Math.Round(CurrentCapacity / MaxCapacity * 100));
    }
}

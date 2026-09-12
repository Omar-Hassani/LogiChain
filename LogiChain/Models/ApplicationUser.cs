using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LogiChain.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        // هل السائق متاح لاستلام شحنة جديدة؟
        public bool IsAvailable { get; set; } = true;

        // ربط الموظف/السائق بشركة معينة (يقبل Null في حال كان Admin عام للنظام)
        public int? CompanyId { get; set; }
        [ForeignKey("CompanyId")]
        public virtual Company? Company { get; set; }

        // الشحنات التي يقودها هذا السائق حالياً
        public virtual ICollection<Shipment> DrivenShipments { get; set; } = new List<Shipment>();
    }
}
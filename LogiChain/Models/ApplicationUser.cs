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

        public bool IsAvailable { get; set; } = true;

        // Company the employee belongs to (null = system-wide admin)
        public int? CompanyId { get; set; }
        [ForeignKey(nameof(CompanyId))]
        public virtual Company? Company { get; set; }

        public virtual ICollection<Shipment> DrivenShipments { get; set; } = new List<Shipment>();

        [NotMapped]
        public string DisplayName => string.IsNullOrWhiteSpace(FullName) ? (Email ?? UserName ?? "") : FullName;
    }
}

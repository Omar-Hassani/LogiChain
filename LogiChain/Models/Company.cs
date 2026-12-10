using System.ComponentModel.DataAnnotations;

namespace LogiChain.Models
{
    public class Company
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم الشركة مطلوب")]
        [StringLength(100, ErrorMessage = "الاسم يجب ألا يتجاوز 100 حرف")]
        [Display(Name = "اسم الشركة")]
        public string Name { get; set; } = string.Empty;

        // Key for future system integrations: generated once, never edited through forms
        [Required]
        public string ApiKey { get; set; } = Guid.NewGuid().ToString();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual ICollection<Warehouse> Warehouses { get; set; } = new List<Warehouse>();
        public virtual ICollection<Shipment> Shipments { get; set; } = new List<Shipment>();
    }
}

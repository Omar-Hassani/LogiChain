using LogiChain.Models;
using LogiChain.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace LogiChain.ViewModels
{
    // Only the fields a user may submit: prevents over-posting of Status, DriverId, TrackingNumber...
    public class ShipmentFormViewModel
    {
        [Required(ErrorMessage = "اسم المرسل مطلوب")]
        [StringLength(100, ErrorMessage = "الاسم يجب ألا يتجاوز 100 حرف")]
        [Display(Name = "اسم المرسل")]
        public string SenderName { get; set; } = string.Empty;

        [Phone(ErrorMessage = "رقم هاتف غير صالح")]
        [StringLength(30)]
        [Display(Name = "هاتف المرسل")]
        public string? SenderPhone { get; set; }

        [Required(ErrorMessage = "اسم المستلم مطلوب")]
        [StringLength(100, ErrorMessage = "الاسم يجب ألا يتجاوز 100 حرف")]
        [Display(Name = "اسم المستلم")]
        public string ReceiverName { get; set; } = string.Empty;

        [Required(ErrorMessage = "البريد الإلكتروني للمستلم مطلوب")]
        [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة")]
        [StringLength(256)]
        [Display(Name = "بريد المستلم")]
        public string ReceiverEmail { get; set; } = string.Empty;

        [Phone(ErrorMessage = "رقم هاتف غير صالح")]
        [StringLength(30)]
        [Display(Name = "هاتف المستلم")]
        public string? ReceiverPhone { get; set; }

        [Required(ErrorMessage = "عنوان التسليم مطلوب")]
        [StringLength(250, ErrorMessage = "العنوان يجب ألا يتجاوز 250 حرفاً")]
        [Display(Name = "عنوان التسليم")]
        public string? DestinationAddress { get; set; }

        [StringLength(500, ErrorMessage = "الوصف يجب ألا يتجاوز 500 حرف")]
        [Display(Name = "وصف المحتوى")]
        public string? Description { get; set; }

        [Range(0.01, 1_000_000, ErrorMessage = "الوزن يجب أن يكون أكبر من صفر")]
        [Display(Name = "الوزن (كغ)")]
        public decimal Weight { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "اختر الشركة")]
        [Display(Name = "الشركة")]
        public int CompanyId { get; set; }

        [Display(Name = "المستودع")]
        public int? WarehouseId { get; set; }

        // Local time as entered in the browser; converted to UTC on save
        [DataType(DataType.DateTime)]
        [Display(Name = "موعد التسليم المتوقع")]
        public DateTime? EstimatedDelivery { get; set; }
    }

    public class ShipmentEditViewModel : ShipmentFormViewModel
    {
        public int Id { get; set; }

        [Display(Name = "حالة الشحنة")]
        public ShipmentStatus Status { get; set; }

        [Display(Name = "السائق")]
        public string? DriverId { get; set; }

        [StringLength(300, ErrorMessage = "الملاحظة يجب ألا تتجاوز 300 حرف")]
        [Display(Name = "ملاحظة على التحديث")]
        public string? Note { get; set; }

        // Display only
        public string TrackingNumber { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public ShipmentStatus CurrentStatus { get; set; }
    }

    public class ShipmentListViewModel
    {
        public IReadOnlyList<Shipment> Items { get; set; } = Array.Empty<Shipment>();
        public string? Search { get; set; }
        public ShipmentStatus? Status { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 15;
        public int TotalCount { get; set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
        public Dictionary<ShipmentStatus, int> StatusCounts { get; set; } = new();
        public int AllCount => StatusCounts.Values.Sum();
    }

    public class ShipmentFilter
    {
        public string? Search { get; set; }
        public ShipmentStatus? Status { get; set; }
        public int? CompanyId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 15;
    }
}

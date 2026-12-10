using System.ComponentModel.DataAnnotations;

namespace LogiChain.Models.Enums
{
    // Values are stored as integers in the database: never renumber existing members.
    public enum ShipmentStatus
    {
        [Display(Name = "تم الإنشاء")]
        Created = 1,

        [Display(Name = "في المستودع")]
        InWarehouse = 2,

        [Display(Name = "تم الإسناد لسائق")]
        Dispatched = 3,

        [Display(Name = "قيد التوصيل")]
        InTransit = 4,

        [Display(Name = "تم التسليم")]
        Delivered = 5,

        [Display(Name = "متأخرة")]
        Delayed = 6,

        [Display(Name = "ملغاة")]
        Cancelled = 7
    }
}

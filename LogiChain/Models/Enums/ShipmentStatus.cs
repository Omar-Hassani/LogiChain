namespace LogiChain.Models.Enums
{
    public enum ShipmentStatus
    {
        Created = 1,      // تم تسجيل الشحنة بالنظام ولكن لم تصل للمستودع بعد
        InWarehouse = 2,  // الشحنة داخل المستودع حالياً
        Dispatched = 3,   // تم تخصيص سائق وشاحنة للشحنة
        InTransit = 4,    // الشحنة في الطريق الآن (تتبع لحظي)
        Delivered = 5,    // تم التسليم بنجاح للعميل
        Delayed = 6       // الشحنة متأخرة (سيقوم الـ Background Worker بتحويلها تلقائياً إذا تأخرت)
    }
}
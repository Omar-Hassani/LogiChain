using LogiChain.Models.Enums;

namespace LogiChain.Helpers
{
    // Single source of truth for how a shipment status looks in the UI
    public static class StatusUi
    {
        public static string Label(this ShipmentStatus status) => status switch
        {
            ShipmentStatus.Created => "تم الإنشاء",
            ShipmentStatus.InWarehouse => "في المستودع",
            ShipmentStatus.Dispatched => "تم الإسناد لسائق",
            ShipmentStatus.InTransit => "قيد التوصيل",
            ShipmentStatus.Delivered => "تم التسليم",
            ShipmentStatus.Delayed => "متأخرة",
            ShipmentStatus.Cancelled => "ملغاة",
            _ => status.ToString()
        };

        // CSS modifier used by .status-badge / .status-dot in site.css
        public static string CssKey(this ShipmentStatus status) => status.ToString().ToLowerInvariant();

        public static string Icon(this ShipmentStatus status) => status switch
        {
            ShipmentStatus.Created => "bi-file-earmark-plus",
            ShipmentStatus.InWarehouse => "bi-building",
            ShipmentStatus.Dispatched => "bi-person-check",
            ShipmentStatus.InTransit => "bi-truck",
            ShipmentStatus.Delivered => "bi-check2-circle",
            ShipmentStatus.Delayed => "bi-exclamation-triangle",
            ShipmentStatus.Cancelled => "bi-x-circle",
            _ => "bi-circle"
        };

        public static IEnumerable<ShipmentStatus> All => Enum.GetValues<ShipmentStatus>();
    }
}

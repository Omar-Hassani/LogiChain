using LogiChain.Models;
using LogiChain.Models.Enums;

namespace LogiChain.ViewModels
{
    public class DashboardViewModel
    {
        public Dictionary<ShipmentStatus, int> StatusCounts { get; set; } = new();
        public int TotalShipments => StatusCounts.Values.Sum();
        public int ActiveShipments => TotalShipments - Count(ShipmentStatus.Delivered) - Count(ShipmentStatus.Cancelled);
        public int CreatedToday { get; set; }
        public int DeliveredThisWeek { get; set; }
        public int? OnTimeRate { get; set; }
        public decimal TotalWeightActive { get; set; }

        public IReadOnlyList<Shipment> RecentShipments { get; set; } = Array.Empty<Shipment>();
        public IReadOnlyList<Shipment> DelayedShipments { get; set; } = Array.Empty<Shipment>();
        public IReadOnlyList<Warehouse> Warehouses { get; set; } = Array.Empty<Warehouse>();
        public IReadOnlyList<ShipmentLog> RecentActivity { get; set; } = Array.Empty<ShipmentLog>();

        // Shipments created per day for the last 14 days (oldest first)
        public IReadOnlyList<DailyCount> Trend { get; set; } = Array.Empty<DailyCount>();

        public int Count(ShipmentStatus status) => StatusCounts.TryGetValue(status, out var c) ? c : 0;
    }

    public record DailyCount(DateTime Day, int Count);
}

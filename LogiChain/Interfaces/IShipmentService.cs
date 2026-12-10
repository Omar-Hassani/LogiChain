using LogiChain.Models;
using LogiChain.Models.Enums;
using LogiChain.ViewModels;

namespace LogiChain.Interfaces
{
    public interface IShipmentService
    {
        Task<Shipment> CreateAsync(ShipmentFormViewModel form, string actor, string? baseUrl);

        // Applies a status change, writes the audit log, notifies live viewers and the receiver.
        // Saves every pending change in the unit of work, including the caller's other edits.
        Task ChangeStatusAsync(Shipment shipment, ShipmentStatus newStatus, string? note, string actor, string? baseUrl);

        Task<bool> UpdateLocationAsync(Shipment shipment, double latitude, double longitude);

        // Returns an error message if the warehouse cannot take the extra weight, otherwise null
        Task<string?> CheckWarehouseCapacityAsync(int? warehouseId, decimal extraWeight, int? excludeShipmentId = null);

        Task RecalculateWarehouseLoadAsync(params int?[] warehouseIds);

        string BuildTrackingUrl(string? baseUrl, string trackingNumber);

        // Statuses that count against a warehouse's capacity
        static readonly ShipmentStatus[] StoredStatuses = { ShipmentStatus.Created, ShipmentStatus.InWarehouse };
    }
}

using LogiChain.Models;
using LogiChain.Models.Enums;
using LogiChain.ViewModels;

namespace LogiChain.Interfaces
{
    public interface IShipmentRepository : IGenericRepository<Shipment>
    {
        // Shipment with company, warehouse, driver and logs (newest first)
        Task<Shipment?> GetShipmentWithFullDetailsAsync(string trackingNumber);
        Task<Shipment?> GetShipmentWithFullDetailsAsync(int id);

        Task<(IReadOnlyList<Shipment> Items, int TotalCount)> GetPagedAsync(ShipmentFilter filter);

        Task<Dictionary<ShipmentStatus, int>> GetStatusCountsAsync(int? companyId);

        Task<IReadOnlyList<Shipment>> GetForDriverAsync(string driverId);

        Task<bool> TrackingNumberExistsAsync(string trackingNumber);
    }
}

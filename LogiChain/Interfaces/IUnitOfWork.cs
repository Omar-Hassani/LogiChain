using LogiChain.Models;

namespace LogiChain.Interfaces
{
    public interface IUnitOfWork
    {
        IShipmentRepository Shipments { get; }
        IGenericRepository<Company> Companies { get; }
        IGenericRepository<Warehouse> Warehouses { get; }
        IGenericRepository<ShipmentLog> ShipmentLogs { get; }

        Task<int> CompleteAsync(CancellationToken cancellationToken = default);
    }
}

using LogiChain.Models;

namespace LogiChain.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IShipmentRepository Shipments { get; }
        IGenericRepository<Company> Companies { get; }
        IGenericRepository<Warehouse> Warehouses { get; }
        IGenericRepository<ShipmentLog> ShipmentLogs { get; }

        Task<int> CompleteAsync(); // الـ SaveChanges الحقيقية تدار هنا
    }
}
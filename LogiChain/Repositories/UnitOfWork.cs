using LogiChain.Data;
using LogiChain.Interfaces;
using LogiChain.Models;

namespace LogiChain.Repositories
{
    // Scoped: the DbContext lifetime is owned by the DI container, so it is not disposed here.
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;

        public IShipmentRepository Shipments { get; }
        public IGenericRepository<Company> Companies { get; }
        public IGenericRepository<Warehouse> Warehouses { get; }
        public IGenericRepository<ShipmentLog> ShipmentLogs { get; }

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;

            Shipments = new ShipmentRepository(_context);
            Companies = new GenericRepository<Company>(_context);
            Warehouses = new GenericRepository<Warehouse>(_context);
            ShipmentLogs = new GenericRepository<ShipmentLog>(_context);
        }

        public Task<int> CompleteAsync(CancellationToken cancellationToken = default) =>
            _context.SaveChangesAsync(cancellationToken);
    }
}

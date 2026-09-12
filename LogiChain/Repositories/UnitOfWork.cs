using LogiChain.Data;
using LogiChain.Interfaces;
using LogiChain.Models;

namespace LogiChain.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;

        public IShipmentRepository Shipments { get; private set; }
        public IGenericRepository<Company> Companies { get; private set; }
        public IGenericRepository<Warehouse> Warehouses { get; private set; }
        public IGenericRepository<ShipmentLog> ShipmentLogs { get; private set; }

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;

            // تهيئة المستودعات وتمرير سياق قاعدة البيانات لها
            Shipments = new ShipmentRepository(_context);
            Companies = new GenericRepository<Company>(_context);
            Warehouses = new GenericRepository<Warehouse>(_context);
            ShipmentLogs = new GenericRepository<ShipmentLog>(_context);
        }

        public async Task<int> CompleteAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
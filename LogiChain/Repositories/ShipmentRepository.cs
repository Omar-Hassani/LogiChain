using LogiChain.Data;
using LogiChain.Interfaces;
using LogiChain.Models;
using LogiChain.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Repositories
{
    public class ShipmentRepository : GenericRepository<Shipment>, IShipmentRepository
    {
        public ShipmentRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Shipment?> GetShipmentWithFullDetailsAsync(string trackingNumber)
        {
            return await _context.Shipments
                .Include(s => s.Company)
                .Include(s => s.Warehouse)
                .Include(s => s.Driver)
                .Include(s => s.ShipmentLogs.OrderByDescending(l => l.Timestamp))
                .FirstOrDefaultAsync(s => s.TrackingNumber == trackingNumber);
        }

        public async Task<IEnumerable<Shipment>> GetActiveShipmentsByCompanyAsync(int companyId)
        {
            return await _context.Shipments
                .Where(s => s.CompanyId == companyId &&
                            s.Status != ShipmentStatus.Delivered)
                .Include(s => s.Driver)
                .ToListAsync();
        }
    }
}
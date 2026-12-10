using LogiChain.Data;
using LogiChain.Interfaces;
using LogiChain.Models;
using LogiChain.Models.Enums;
using LogiChain.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Repositories
{
    public class ShipmentRepository : GenericRepository<Shipment>, IShipmentRepository
    {
        public ShipmentRepository(ApplicationDbContext context) : base(context)
        {
        }

        private IQueryable<Shipment> WithDetails() => _context.Shipments
            .Include(s => s.Company)
            .Include(s => s.Warehouse)
            .Include(s => s.Driver)
            .Include(s => s.ShipmentLogs.OrderByDescending(l => l.Timestamp))
            .AsSplitQuery();

        public Task<Shipment?> GetShipmentWithFullDetailsAsync(string trackingNumber)
        {
            var normalized = trackingNumber.Trim().ToUpperInvariant();
            return WithDetails().FirstOrDefaultAsync(s => s.TrackingNumber == normalized);
        }

        public Task<Shipment?> GetShipmentWithFullDetailsAsync(int id) =>
            WithDetails().FirstOrDefaultAsync(s => s.Id == id);

        public async Task<(IReadOnlyList<Shipment> Items, int TotalCount)> GetPagedAsync(ShipmentFilter filter)
        {
            IQueryable<Shipment> query = _context.Shipments.AsNoTracking();

            if (filter.CompanyId.HasValue)
                query = query.Where(s => s.CompanyId == filter.CompanyId.Value);

            if (filter.Status.HasValue)
                query = query.Where(s => s.Status == filter.Status.Value);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var term = filter.Search.Trim();
                query = query.Where(s =>
                    s.TrackingNumber.Contains(term) ||
                    s.SenderName.Contains(term) ||
                    s.ReceiverName.Contains(term) ||
                    s.ReceiverEmail.Contains(term));
            }

            var total = await query.CountAsync();

            var page = Math.Max(1, filter.Page);
            var items = await query
                .Include(s => s.Company)
                .Include(s => s.Warehouse)
                .Include(s => s.Driver)
                .OrderByDescending(s => s.CreatedAt)
                .Skip((page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<Dictionary<ShipmentStatus, int>> GetStatusCountsAsync(int? companyId)
        {
            var query = _context.Shipments.AsNoTracking();
            if (companyId.HasValue) query = query.Where(s => s.CompanyId == companyId.Value);

            return await query
                .GroupBy(s => s.Status)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);
        }

        public async Task<IReadOnlyList<Shipment>> GetForDriverAsync(string driverId) =>
            await _context.Shipments.AsNoTracking()
                .Include(s => s.Warehouse)
                .Where(s => s.DriverId == driverId)
                .OrderBy(s => s.Status == ShipmentStatus.Delivered || s.Status == ShipmentStatus.Cancelled)
                .ThenByDescending(s => s.CreatedAt)
                .Take(100)
                .ToListAsync();

        public Task<bool> TrackingNumberExistsAsync(string trackingNumber) =>
            _context.Shipments.AnyAsync(s => s.TrackingNumber == trackingNumber);
    }
}

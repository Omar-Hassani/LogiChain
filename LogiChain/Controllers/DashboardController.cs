using LogiChain.Helpers;
using LogiChain.Interfaces;
using LogiChain.Models.Enums;
using LogiChain.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Controllers
{
    [Authorize(Roles = Roles.Staff)]
    public class DashboardController : AppController
    {
        private readonly IUnitOfWork _unitOfWork;

        public DashboardController(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<IActionResult> Index()
        {
            var scope = CompanyScope;
            var shipments = _unitOfWork.Shipments.Query().AsNoTracking()
                .Where(s => scope == null || s.CompanyId == scope);

            var todayUtc = DateTime.Today.ToUniversalTime();
            var weekAgo = DateTime.UtcNow.AddDays(-7);
            var trendStart = DateTime.Today.AddDays(-13);
            var trendStartUtc = trendStart.ToUniversalTime();

            var delivered = shipments.Where(s => s.Status == ShipmentStatus.Delivered && s.DeliveredAt != null);
            var deliveredWithEta = await delivered.CountAsync(s => s.EstimatedDelivery != null);
            var deliveredOnTime = await delivered.CountAsync(s => s.EstimatedDelivery != null && s.DeliveredAt <= s.EstimatedDelivery);

            var createdDates = await shipments
                .Where(s => s.CreatedAt >= trendStartUtc)
                .Select(s => s.CreatedAt)
                .ToListAsync();
            var trend = Enumerable.Range(0, 14)
                .Select(i => trendStart.AddDays(i))
                .Select(day => new DailyCount(day, createdDates.Count(c =>
                    DateTime.SpecifyKind(c, DateTimeKind.Utc).ToLocalTime().Date == day)))
                .ToList();

            var model = new DashboardViewModel
            {
                StatusCounts = await _unitOfWork.Shipments.GetStatusCountsAsync(scope),
                CreatedToday = await shipments.CountAsync(s => s.CreatedAt >= todayUtc),
                DeliveredThisWeek = await delivered.CountAsync(s => s.DeliveredAt >= weekAgo),
                OnTimeRate = deliveredWithEta == 0 ? null : (int)Math.Round(deliveredOnTime * 100.0 / deliveredWithEta),
                TotalWeightActive = await shipments
                    .Where(s => s.Status != ShipmentStatus.Delivered && s.Status != ShipmentStatus.Cancelled)
                    .SumAsync(s => (decimal?)s.Weight) ?? 0,
                RecentShipments = await shipments
                    .Include(s => s.Company)
                    .Include(s => s.Driver)
                    .OrderByDescending(s => s.CreatedAt)
                    .Take(6)
                    .ToListAsync(),
                DelayedShipments = await shipments
                    .Where(s => s.Status == ShipmentStatus.Delayed)
                    .OrderBy(s => s.EstimatedDelivery)
                    .Take(5)
                    .ToListAsync(),
                Warehouses = await _unitOfWork.Warehouses.Query().AsNoTracking()
                    .Where(w => scope == null || w.CompanyId == scope)
                    .OrderByDescending(w => w.MaxCapacity == 0 ? 0 : w.CurrentCapacity / w.MaxCapacity)
                    .Take(5)
                    .ToListAsync(),
                RecentActivity = await _unitOfWork.ShipmentLogs.Query().AsNoTracking()
                    .Include(l => l.Shipment)
                    .Where(l => scope == null || l.Shipment!.CompanyId == scope)
                    .OrderByDescending(l => l.Timestamp)
                    .Take(8)
                    .ToListAsync(),
                Trend = trend
            };

            return View(model);
        }
    }
}

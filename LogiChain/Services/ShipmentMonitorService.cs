using LogiChain.Interfaces;
using LogiChain.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Services
{
    // Marks overdue shipments as Delayed once a minute
    public class ShipmentMonitorService : BackgroundService
    {
        private static readonly TimeSpan Period = TimeSpan.FromMinutes(1);

        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ShipmentMonitorService> _logger;

        public ShipmentMonitorService(IServiceProvider serviceProvider, ILogger<ShipmentMonitorService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Shipment monitor started.");
            using var timer = new PeriodicTimer(Period);

            do
            {
                try
                {
                    await CheckDelayedShipmentsAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Shipment monitor failed.");
                }
            }
            while (await WaitAsync(timer, stoppingToken));
        }

        private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
        {
            try { return await timer.WaitForNextTickAsync(ct); }
            catch (OperationCanceledException) { return false; }
        }

        private async Task CheckDelayedShipmentsAsync(CancellationToken ct)
        {
            // The hosted service is a singleton while the DbContext is scoped: create a scope per run
            using var scope = _serviceProvider.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var shipmentService = scope.ServiceProvider.GetRequiredService<IShipmentService>();

            var now = DateTime.UtcNow;
            var overdue = await unitOfWork.Shipments.Query()
                .Where(s => s.EstimatedDelivery != null && s.EstimatedDelivery < now &&
                            s.Status != ShipmentStatus.Delivered &&
                            s.Status != ShipmentStatus.Cancelled &&
                            s.Status != ShipmentStatus.Delayed)
                .OrderBy(s => s.EstimatedDelivery)
                .Take(200)
                .ToListAsync(ct);

            foreach (var shipment in overdue)
            {
                await shipmentService.ChangeStatusAsync(shipment, ShipmentStatus.Delayed,
                    "تنبيه آلي: تجاوزت الشحنة موعد التسليم المتوقع.", "النظام", null);
                _logger.LogWarning("Shipment {Tracking} marked as delayed.", shipment.TrackingNumber);
            }
        }
    }
}

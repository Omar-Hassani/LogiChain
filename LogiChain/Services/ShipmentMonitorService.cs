using LogiChain.Interfaces;
using LogiChain.Models.Enums;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace LogiChain.Services
{
    // 💡 الكلاس يرث من BackgroundService المدمج في دوت نت للأتمتة
    public class ShipmentMonitorService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ShipmentMonitorService> _logger;
        private readonly TimeSpan _period = TimeSpan.FromMinutes(1); // الوقت المستغرق بين كل فحص (دقيقة واحدة)

        public ShipmentMonitorService(IServiceProvider serviceProvider, ILogger<ShipmentMonitorService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🚀 Shipment Monitor Background Service is starting...");

            // حلقة تكرارية تستمر في العمل طالما أن السيرفر يعمل ولم يتم إطفاؤه
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _logger.LogInformation("🔍 Background Worker checking for delayed shipments at: {time}", DateTime.UtcNow);

                    // ⚠️ معلومة هندسية: الـ Background Service يعتبر (Singleton)، بينما الـ DbContext يعتبر (Scoped).
                    // لذلك لا يجوز حقن الـ UnitOfWork مباشرة في الكونستركتور، بل ننشئ Scope مؤقت هنا لقراءة قاعدة البيانات بأمان.
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                        // جلب الشحنات التي تجاوزت موعدها ولم تسلم بعد
                        var delayedShipments = await unitOfWork.Shipments.FindAsync(s =>
                            s.Status != ShipmentStatus.Delivered &&
                            s.Status != ShipmentStatus.Delayed &&
                            s.EstimatedDelivery < DateTime.UtcNow);

                        if (delayedShipments.Any())
                        {
                            foreach (var shipment in delayedShipments)
                            {
                                shipment.Status = ShipmentStatus.Delayed;
                                unitOfWork.Shipments.Update(shipment);

                                // إضافة سجل جديد في الـ History يفيد بأن النظام هو من رصد التأخير تلقائياً
                                var log = new Models.ShipmentLog
                                {
                                    ShipmentId = shipment.Id,
                                    StatusUpdated = ShipmentStatus.Delayed,
                                    Notes = "System Automated Warning: Shipment tagged as DELAYED due to exceeding estimated delivery time.",
                                    Timestamp = DateTime.UtcNow
                                };
                                await unitOfWork.ShipmentLogs.AddAsync(log);

                                _logger.LogWarning("⚠️ Shipment {Tracking} has been marked as DELAYED automatically.", shipment.TrackingNumber);
                            }

                            // حفظ التعديلات في قاعدة البيانات
                            await unitOfWork.CompleteAsync();
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ An error occurred inside Shipment Monitor Background Service.");
                }

                // انتظر لمدة دقيقة قبل الفحص التالي
                await Task.Delay(_period, stoppingToken);
            }

            _logger.LogInformation("🛑 Shipment Monitor Background Service is stopping.");
        }
    }
}
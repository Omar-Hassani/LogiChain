using System.Net;
using System.Security.Cryptography;
using LogiChain.Helpers;
using LogiChain.Hubs;
using LogiChain.Interfaces;
using LogiChain.Models;
using LogiChain.Models.Enums;
using LogiChain.ViewModels;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Services
{
    public class ShipmentService : IShipmentService
    {
        private const string TrackingAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no 0/O/1/I ambiguity

        private readonly IUnitOfWork _unitOfWork;
        private readonly IHubContext<TrackingHub> _hub;
        private readonly IEmailQueue _emailQueue;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ShipmentService> _logger;

        public ShipmentService(
            IUnitOfWork unitOfWork,
            IHubContext<TrackingHub> hub,
            IEmailQueue emailQueue,
            IConfiguration configuration,
            ILogger<ShipmentService> logger)
        {
            _unitOfWork = unitOfWork;
            _hub = hub;
            _emailQueue = emailQueue;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<Shipment> CreateAsync(ShipmentFormViewModel form, string actor, string? baseUrl)
        {
            var shipment = new Shipment
            {
                TrackingNumber = await GenerateTrackingNumberAsync(),
                SenderName = form.SenderName.Trim(),
                SenderPhone = form.SenderPhone?.Trim(),
                ReceiverName = form.ReceiverName.Trim(),
                ReceiverEmail = form.ReceiverEmail.Trim(),
                ReceiverPhone = form.ReceiverPhone?.Trim(),
                DestinationAddress = form.DestinationAddress?.Trim(),
                Description = form.Description?.Trim(),
                Weight = form.Weight,
                CompanyId = form.CompanyId,
                WarehouseId = form.WarehouseId,
                EstimatedDelivery = TimeHelper.LocalInputToUtc(form.EstimatedDelivery),
                Status = form.WarehouseId.HasValue ? ShipmentStatus.InWarehouse : ShipmentStatus.Created,
                CreatedAt = DateTime.UtcNow
            };

            shipment.ShipmentLogs.Add(new ShipmentLog
            {
                StatusUpdated = shipment.Status,
                Notes = "تم تسجيل الشحنة في النظام.",
                CreatedBy = actor,
                Timestamp = DateTime.UtcNow
            });

            await _unitOfWork.Shipments.AddAsync(shipment);
            await _unitOfWork.CompleteAsync();
            await RecalculateWarehouseLoadAsync(shipment.WarehouseId);

            _logger.LogInformation("Shipment {Tracking} created by {Actor}", shipment.TrackingNumber, actor);
            return shipment;
        }

        public async Task ChangeStatusAsync(Shipment shipment, ShipmentStatus newStatus, string? note, string actor, string? baseUrl)
        {
            var oldStatus = shipment.Status;
            var statusChanged = oldStatus != newStatus;

            shipment.Status = newStatus;
            if (newStatus == ShipmentStatus.Delivered && statusChanged) shipment.DeliveredAt = DateTime.UtcNow;
            if (newStatus != ShipmentStatus.Delivered) shipment.DeliveredAt = null;

            var log = new ShipmentLog
            {
                ShipmentId = shipment.Id,
                StatusUpdated = newStatus,
                Notes = string.IsNullOrWhiteSpace(note)
                    ? (statusChanged ? $"تم تغيير الحالة من «{oldStatus.Label()}» إلى «{newStatus.Label()}»." : "تم تحديث بيانات الشحنة.")
                    : note.Trim(),
                Latitude = shipment.LastLatitude,
                Longitude = shipment.LastLongitude,
                CreatedBy = actor,
                Timestamp = DateTime.UtcNow
            };

            await _unitOfWork.ShipmentLogs.AddAsync(log);
            await _unitOfWork.CompleteAsync();
            await RecalculateWarehouseLoadAsync(shipment.WarehouseId);

            if (!statusChanged) return;

            await _hub.Clients.Group(TrackingHub.GroupName(shipment.TrackingNumber)).SendAsync("StatusChanged", new
            {
                status = newStatus.ToString(),
                label = newStatus.Label(),
                cssKey = newStatus.CssKey(),
                icon = newStatus.Icon(),
                note = log.Notes,
                time = log.Timestamp.ToLocalDisplay()
            });

            if ((newStatus is ShipmentStatus.InTransit or ShipmentStatus.Delivered or ShipmentStatus.Delayed)
                &&!string.IsNullOrWhiteSpace(shipment.ReceiverEmail))
            {
                QueueStatusEmail(shipment, baseUrl);
            }
        }

        public async Task<bool> UpdateLocationAsync(Shipment shipment, double latitude, double longitude)
        {
            if (latitude is < -90 or > 90 || longitude is < -180 or > 180) return false;

            shipment.LastLatitude = latitude;
            shipment.LastLongitude = longitude;
            shipment.LastLocationAt = DateTime.UtcNow;
            await _unitOfWork.CompleteAsync();

            await _hub.Clients.Group(TrackingHub.GroupName(shipment.TrackingNumber)).SendAsync("LocationUpdated", new
            {
                lat = latitude,
                lng = longitude,
                time = shipment.LastLocationAt.Value.ToLocalDisplay("HH:mm:ss")
            });
            return true;
        }

        public async Task<string?> CheckWarehouseCapacityAsync(int? warehouseId, decimal extraWeight, int? excludeShipmentId = null)
        {
            if (!warehouseId.HasValue) return null;

            var warehouse = await _unitOfWork.Warehouses.GetByIdAsync(warehouseId.Value);
            if (warehouse == null) return "المستودع المحدد غير موجود.";

            var currentLoad = await _unitOfWork.Shipments.Query()
                .Where(s => s.WarehouseId == warehouseId &&
                            IShipmentService.StoredStatuses.Contains(s.Status) &&
                            (excludeShipmentId == null || s.Id != excludeShipmentId))
                .SumAsync(s => (decimal?)s.Weight) ?? 0;

            var available = warehouse.MaxCapacity - currentLoad;
            return extraWeight > available
                ? $"السعة المتاحة في مستودع «{warehouse.Name}» هي {Math.Max(0, available):N2} كغ فقط."
                : null;
        }

        public async Task RecalculateWarehouseLoadAsync(params int?[] warehouseIds)
        {
            foreach (var id in warehouseIds.Where(i => i.HasValue).Select(i => i!.Value).Distinct())
            {
                var warehouse = await _unitOfWork.Warehouses.GetByIdAsync(id);
                if (warehouse == null) continue;

                warehouse.CurrentCapacity = await _unitOfWork.Shipments.Query()
                    .Where(s => s.WarehouseId == id && IShipmentService.StoredStatuses.Contains(s.Status))
                    .SumAsync(s => (decimal?)s.Weight) ?? 0;
            }
            await _unitOfWork.CompleteAsync();
        }

        public string BuildTrackingUrl(string? baseUrl, string trackingNumber)
        {
            // A configured public URL wins over the request host (needed behind proxies)
            var root = (_configuration["App:PublicBaseUrl"] ?? baseUrl ?? "").TrimEnd('/');
            return $"{root}/Shipment/Track?trackingNumber={Uri.EscapeDataString(trackingNumber)}";
        }

        private async Task<string> GenerateTrackingNumberAsync()
        {
            for (var attempt = 0; attempt < 10; attempt++)
            {
                var chars = new char[8];
                for (var i = 0; i < chars.Length; i++)
                    chars[i] = TrackingAlphabet[RandomNumberGenerator.GetInt32(TrackingAlphabet.Length)];

                var candidate = "LC-" + new string(chars);
                if (!await _unitOfWork.Shipments.TrackingNumberExistsAsync(candidate))
                    return candidate;
            }
            throw new InvalidOperationException("Could not generate a unique tracking number.");
        }

        private void QueueStatusEmail(Shipment shipment, string? baseUrl)
        {
            static string e(string? s) => WebUtility.HtmlEncode(s ?? "");
            var url = BuildTrackingUrl(baseUrl, shipment.TrackingNumber);
            var subject = $"LogiChain | تحديث الشحنة {shipment.TrackingNumber}: {shipment.Status.Label()}";

            var body = $@"
<div dir='rtl' style='font-family:Tahoma,Arial,sans-serif;max-width:560px;margin:auto;background:#f6f8fb;padding:24px'>
  <div style='background:#fff;border-radius:12px;padding:28px;border:1px solid #e5e9f0'>
    <h2 style='margin:0 0 4px;color:#1d4ed8'>LogiChain</h2>
    <p style='margin:0 0 20px;color:#64748b;font-size:13px'>إشعار تلقائي بتحديث حالة الشحنة</p>
    <p style='color:#0f172a'>مرحباً {e(shipment.ReceiverName)}،</p>
    <p style='color:#334155'>تم تحديث حالة شحنتك. إليك آخر التفاصيل:</p>
    <table style='width:100%;border-collapse:collapse;margin:16px 0;font-size:14px'>
      <tr><td style='padding:8px;color:#64748b'>رقم التتبع</td><td style='padding:8px;font-weight:bold;direction:ltr;text-align:right'>{e(shipment.TrackingNumber)}</td></tr>
      <tr><td style='padding:8px;color:#64748b'>الحالة الحالية</td><td style='padding:8px'><span style='background:#dbeafe;color:#1d4ed8;padding:4px 10px;border-radius:999px;font-weight:bold'>{e(shipment.Status.Label())}</span></td></tr>
      <tr><td style='padding:8px;color:#64748b'>الوزن</td><td style='padding:8px'>{shipment.Weight:N2} كغ</td></tr>
    </table>
    <div style='text-align:center;margin-top:24px'>
      <a href='{e(url)}' style='background:#1d4ed8;color:#fff;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold;display:inline-block'>تتبّع شحنتك مباشرة</a>
    </div>
  </div>
  <p style='font-size:12px;color:#94a3b8;text-align:center;margin-top:16px'>شكراً لثقتك بـ LogiChain. هذه رسالة آلية، يرجى عدم الرد عليها.</p>
</div>";

            _emailQueue.Enqueue(new EmailMessage(shipment.ReceiverEmail, subject, body));
        }
    }
}

using LogiChain.Helpers;
using LogiChain.Interfaces;
using LogiChain.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LogiChain.Hubs
{
    public class TrackingHub : Hub
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IShipmentService _shipmentService;

        public TrackingHub(IUnitOfWork unitOfWork, IShipmentService shipmentService)
        {
            _unitOfWork = unitOfWork;
            _shipmentService = shipmentService;
        }

        public static string GroupName(string trackingNumber) => "shipment:" + trackingNumber.Trim().ToUpperInvariant();

        // Public: anyone holding a tracking number can watch it (same as the public Track page)
        public async Task JoinShipmentTracking(string trackingNumber)
        {
            if (string.IsNullOrWhiteSpace(trackingNumber) || trackingNumber.Length > 20) return;
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(trackingNumber));
        }

        public Task LeaveShipmentTracking(string trackingNumber) =>
            Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(trackingNumber));

        // Only the assigned driver (or staff) may report a position, and only for an active shipment
        [Authorize(Roles = Roles.All)]
        public async Task SendLocationUpdate(string trackingNumber, double latitude, double longitude)
        {
            var shipment = (await _unitOfWork.Shipments.FindAsync(s => s.TrackingNumber == trackingNumber)).FirstOrDefault();
            if (shipment == null) throw new HubException("الشحنة غير موجودة.");

            var user = Context.User!;
            var isStaff = user.IsInRole(Roles.Admin) || user.IsInRole(Roles.Dispatcher);
            if (!isStaff && shipment.DriverId != user.GetUserId())
                throw new HubException("هذه الشحنة غير مسندة إليك.");

            if (shipment.Status is not (ShipmentStatus.Dispatched or ShipmentStatus.InTransit or ShipmentStatus.Delayed))
                throw new HubException("لا يمكن إرسال الموقع إلا لشحنة قيد التوصيل.");

            if (!await _shipmentService.UpdateLocationAsync(shipment, latitude, longitude))
                throw new HubException("إحداثيات غير صالحة.");
        }
    }
}

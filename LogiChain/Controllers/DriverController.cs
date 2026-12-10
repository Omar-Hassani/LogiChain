using LogiChain.Helpers;
using LogiChain.Interfaces;
using LogiChain.Models;
using LogiChain.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LogiChain.Controllers
{
    [Authorize(Roles = Roles.All)]
    public class DriverController : AppController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IShipmentService _shipmentService;

        public DriverController(IUnitOfWork unitOfWork, IShipmentService shipmentService)
        {
            _unitOfWork = unitOfWork;
            _shipmentService = shipmentService;
        }

        private bool IsStaff => User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Dispatcher);

        // "My shipments" for the signed-in driver
        public async Task<IActionResult> Index()
        {
            if (IsStaff && !User.IsInRole(Roles.Driver))
                return RedirectToAction("Index", "Shipment");

            var shipments = await _unitOfWork.Shipments.GetForDriverAsync(User.GetUserId()!);
            return View(shipments);
        }

        // Live delivery panel for one shipment
        public async Task<IActionResult> Run(string trackingNumber)
        {
            if (string.IsNullOrWhiteSpace(trackingNumber)) return RedirectToAction(nameof(Index));

            var shipment = await _unitOfWork.Shipments.GetShipmentWithFullDetailsAsync(trackingNumber);
            if (shipment == null || !CanOperate(shipment)) return NotFound();

            return View(shipment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, ShipmentStatus status, string? note)
        {
            var shipment = await _unitOfWork.Shipments.GetByIdAsync(id);
            if (shipment == null || !CanOperate(shipment)) return NotFound();

            var allowed = shipment.Status switch
            {
                ShipmentStatus.Dispatched => status == ShipmentStatus.InTransit,
                ShipmentStatus.InTransit or ShipmentStatus.Delayed => status is ShipmentStatus.Delivered or ShipmentStatus.Delayed,
                _ => false
            };

            if (!allowed)
            {
                NotifyError($"لا يمكن الانتقال من «{shipment.Status.Label()}» إلى «{status.Label()}».");
                return RedirectToAction(nameof(Run), new { trackingNumber = shipment.TrackingNumber });
            }

            var defaultNote = status switch
            {
                ShipmentStatus.InTransit => "انطلق السائق في رحلة التوصيل.",
                ShipmentStatus.Delivered => "تم تسليم الشحنة إلى المستلم.",
                ShipmentStatus.Delayed => "أبلغ السائق عن تأخير في التوصيل.",
                _ => null
            };

            await _shipmentService.ChangeStatusAsync(shipment, status,
                string.IsNullOrWhiteSpace(note) ? defaultNote : note, Actor, BaseUrl);

            NotifySuccess($"تم تحديث حالة الشحنة إلى «{status.Label()}».");
            return RedirectToAction(nameof(Run), new { trackingNumber = shipment.TrackingNumber });
        }

        private bool CanOperate(Shipment shipment) =>
            IsStaff ? CanAccess(shipment) : shipment.DriverId == User.GetUserId();
    }
}

using LogiChain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LogiChain.Controllers
{
    [Authorize(Roles ="Admin,Driver")]
    public class DriverController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public DriverController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // شاشة السائق الخاصة بشحنة معينة
        public async Task<IActionResult> Index(string trackingNumber)
        {
            if (string.IsNullOrEmpty(trackingNumber))
            {
                return BadRequest("Tracking number is required.");
            }

            var shipment = await _unitOfWork.Shipments.GetShipmentWithFullDetailsAsync(trackingNumber);
            if (shipment == null) return NotFound();

            return View(shipment);
        }
    }
}
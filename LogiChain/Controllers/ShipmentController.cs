using LogiChain.Helpers;
using LogiChain.Interfaces;
using LogiChain.Models;
using LogiChain.Models.Enums;
using LogiChain.Services;
using LogiChain.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Controllers
{
    [Authorize(Roles = Roles.Staff)]
    public class ShipmentController : AppController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IShipmentService _shipmentService;
        private readonly IQrCodeService _qrCodes;
        private readonly UserManager<ApplicationUser> _userManager;

        public ShipmentController(
            IUnitOfWork unitOfWork,
            IShipmentService shipmentService,
            IQrCodeService qrCodes,
            UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _shipmentService = shipmentService;
            _qrCodes = qrCodes;
            _userManager = userManager;
        }

        // ---------- List ----------
        public async Task<IActionResult> Index(string? search, ShipmentStatus? status, int page = 1)
        {
            var filter = new ShipmentFilter { Search = search, Status = status, CompanyId = CompanyScope, Page = page };
            var (items, total) = await _unitOfWork.Shipments.GetPagedAsync(filter);

            return View(new ShipmentListViewModel
            {
                Items = items,
                Search = search,
                Status = status,
                Page = Math.Max(1, page),
                PageSize = filter.PageSize,
                TotalCount = total,
                StatusCounts = await _unitOfWork.Shipments.GetStatusCountsAsync(CompanyScope)
            });
        }

        // ---------- Create ----------
        public async Task<IActionResult> Create()
        {
            var form = new ShipmentFormViewModel();
            if (CompanyScope.HasValue) form.CompanyId = CompanyScope.Value;
            await LoadFormListsAsync(form.CompanyId, form.WarehouseId);
            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ShipmentFormViewModel form)
        {
            if (CompanyScope.HasValue) form.CompanyId = CompanyScope.Value;
            await ValidateFormAsync(form, null);

            if (!ModelState.IsValid)
            {
                await LoadFormListsAsync(form.CompanyId, form.WarehouseId);
                return View(form);
            }

            var shipment = await _shipmentService.CreateAsync(form, Actor, BaseUrl);
            NotifySuccess($"تم إنشاء الشحنة {shipment.TrackingNumber} بنجاح.");
            return RedirectToAction(nameof(Details), new { id = shipment.Id });
        }

        // ---------- Details / Label ----------
        public async Task<IActionResult> Details(int id)
        {
            var shipment = await _unitOfWork.Shipments.GetShipmentWithFullDetailsAsync(id);
            if (shipment == null || !CanAccess(shipment)) return NotFound();
            return View(shipment);
        }

        public async Task<IActionResult> Label(int id)
        {
            var shipment = await _unitOfWork.Shipments.GetShipmentWithFullDetailsAsync(id);
            if (shipment == null || !CanAccess(shipment)) return NotFound();
            return View(shipment);
        }

        // ---------- Edit / dispatch ----------
        public async Task<IActionResult> Edit(int id)
        {
            var shipment = await _unitOfWork.Shipments.GetShipmentWithFullDetailsAsync(id);
            if (shipment == null || !CanAccess(shipment)) return NotFound();

            if (shipment.IsFinal && !User.IsInRole(Roles.Admin))
            {
                NotifyError("لا يمكن تعديل شحنة مُسلّمة أو ملغاة. تواصل مع مدير النظام.");
                return RedirectToAction(nameof(Details), new { id });
            }

            var form = new ShipmentEditViewModel
            {
                Id = shipment.Id,
                TrackingNumber = shipment.TrackingNumber,
                CreatedAt = shipment.CreatedAt,
                CurrentStatus = shipment.Status,
                Status = shipment.Status,
                SenderName = shipment.SenderName,
                SenderPhone = shipment.SenderPhone,
                ReceiverName = shipment.ReceiverName,
                ReceiverEmail = shipment.ReceiverEmail,
                ReceiverPhone = shipment.ReceiverPhone,
                DestinationAddress = shipment.DestinationAddress,
                Description = shipment.Description,
                Weight = shipment.Weight,
                CompanyId = shipment.CompanyId,
                WarehouseId = shipment.WarehouseId,
                DriverId = shipment.DriverId,
                EstimatedDelivery = TimeHelper.UtcToLocalInput(shipment.EstimatedDelivery)
            };

            await LoadFormListsAsync(form.CompanyId, form.WarehouseId, includeDrivers: true);
            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ShipmentEditViewModel form)
        {
            if (id != form.Id) return BadRequest();

            var shipment = await _unitOfWork.Shipments.GetByIdAsync(id);
            if (shipment == null || !CanAccess(shipment)) return NotFound();
            if (shipment.IsFinal && !User.IsInRole(Roles.Admin)) return Forbid();

            // Company is fixed after creation
            form.CompanyId = shipment.CompanyId;
            await ValidateFormAsync(form, shipment);

            if (!string.IsNullOrEmpty(form.DriverId))
            {
                var driver = await _userManager.FindByIdAsync(form.DriverId);
                if (driver == null || !await _userManager.IsInRoleAsync(driver, Roles.Driver) ||
                    (driver.CompanyId.HasValue && driver.CompanyId != shipment.CompanyId))
                {
                    ModelState.AddModelError(nameof(form.DriverId), "السائق المحدد غير صالح لهذه الشحنة.");
                }
            }

            if ((form.Status is ShipmentStatus.Dispatched or ShipmentStatus.InTransit) && string.IsNullOrEmpty(form.DriverId))
                ModelState.AddModelError(nameof(form.DriverId), "يجب إسناد الشحنة إلى سائق قبل إرسالها.");

            if (form.Status == ShipmentStatus.InWarehouse && !form.WarehouseId.HasValue)
                ModelState.AddModelError(nameof(form.WarehouseId), "حدد المستودع الذي توجد فيه الشحنة.");

            if (!ModelState.IsValid)
            {
                form.TrackingNumber = shipment.TrackingNumber;
                form.CreatedAt = shipment.CreatedAt;
                form.CurrentStatus = shipment.Status;
                await LoadFormListsAsync(form.CompanyId, form.WarehouseId, includeDrivers: true);
                return View(form);
            }

            var oldWarehouseId = shipment.WarehouseId;
            var driverChanged = shipment.DriverId != NullIfEmpty(form.DriverId);

            shipment.SenderName = form.SenderName.Trim();
            shipment.SenderPhone = form.SenderPhone?.Trim();
            shipment.ReceiverName = form.ReceiverName.Trim();
            shipment.ReceiverEmail = form.ReceiverEmail.Trim();
            shipment.ReceiverPhone = form.ReceiverPhone?.Trim();
            shipment.DestinationAddress = form.DestinationAddress?.Trim();
            shipment.Description = form.Description?.Trim();
            shipment.Weight = form.Weight;
            shipment.WarehouseId = form.WarehouseId;
            shipment.DriverId = NullIfEmpty(form.DriverId);
            shipment.EstimatedDelivery = TimeHelper.LocalInputToUtc(form.EstimatedDelivery);

            // Assigning a driver to a waiting shipment dispatches it automatically
            var newStatus = form.Status;
            if (driverChanged && shipment.DriverId != null && newStatus == shipment.Status &&
                (newStatus is ShipmentStatus.Created or ShipmentStatus.InWarehouse))
            {
                newStatus = ShipmentStatus.Dispatched;
            }

            var note = form.Note;
            if (string.IsNullOrWhiteSpace(note) && driverChanged && shipment.DriverId != null)
            {
                var driver = await _userManager.FindByIdAsync(shipment.DriverId);
                note = $"تم إسناد الشحنة إلى السائق {driver?.DisplayName}.";
            }

            await _shipmentService.ChangeStatusAsync(shipment, newStatus, note, Actor, BaseUrl);
            await _shipmentService.RecalculateWarehouseLoadAsync(oldWarehouseId);

            NotifySuccess("تم حفظ التعديلات بنجاح.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---------- Cancel (soft delete) ----------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string? reason)
        {
            var shipment = await _unitOfWork.Shipments.GetByIdAsync(id);
            if (shipment == null || !CanAccess(shipment)) return NotFound();

            if (shipment.IsFinal)
            {
                NotifyError("لا يمكن إلغاء شحنة مُسلّمة أو ملغاة مسبقاً.");
                return RedirectToAction(nameof(Details), new { id });
            }

            var note = string.IsNullOrWhiteSpace(reason) ? "تم إلغاء الشحنة." : $"تم إلغاء الشحنة. السبب: {reason.Trim()}";
            await _shipmentService.ChangeStatusAsync(shipment, ShipmentStatus.Cancelled, note, Actor, BaseUrl);

            NotifySuccess($"تم إلغاء الشحنة {shipment.TrackingNumber}.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---------- Public tracking ----------
        [AllowAnonymous]
        [EnableRateLimiting("tracking")]
        public async Task<IActionResult> Track(string? trackingNumber)
        {
            ViewBag.TrackingNumber = trackingNumber?.Trim();
            if (string.IsNullOrWhiteSpace(trackingNumber)) return View(model: null);

            var shipment = await _unitOfWork.Shipments.GetShipmentWithFullDetailsAsync(trackingNumber);
            if (shipment == null)
            {
                ViewBag.ErrorMessage = "لم نعثر على شحنة بهذا الرقم. تأكد من رقم التتبع وحاول مجدداً.";
                return View(model: null);
            }

            return View(shipment);
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
        public IActionResult Qr(string trackingNumber)
        {
            if (string.IsNullOrWhiteSpace(trackingNumber) || trackingNumber.Length > 20) return BadRequest();
            var png = _qrCodes.GeneratePng(_shipmentService.BuildTrackingUrl(BaseUrl, trackingNumber.Trim().ToUpperInvariant()));
            return File(png, "image/png");
        }

        // ---------- Helpers ----------
        private async Task ValidateFormAsync(ShipmentFormViewModel form, Shipment? existing)
        {
            if (!CanAccessCompany(form.CompanyId) || !await _unitOfWork.Companies.AnyAsync(c => c.Id == form.CompanyId))
                ModelState.AddModelError(nameof(form.CompanyId), "الشركة المحددة غير صالحة.");

            if (form.WarehouseId.HasValue)
            {
                var warehouse = await _unitOfWork.Warehouses.GetByIdAsync(form.WarehouseId.Value);
                if (warehouse == null || warehouse.CompanyId != form.CompanyId)
                {
                    ModelState.AddModelError(nameof(form.WarehouseId), "المستودع لا يتبع الشركة المحددة.");
                }
                else
                {
                    var stays = form is ShipmentEditViewModel edit
                        ? IShipmentService.StoredStatuses.Contains(edit.Status)
                        : true;
                    if (stays)
                    {
                        var error = await _shipmentService.CheckWarehouseCapacityAsync(form.WarehouseId, form.Weight, existing?.Id);
                        if (error != null) ModelState.AddModelError(nameof(form.WarehouseId), error);
                    }
                }
            }

            if (existing == null && form.EstimatedDelivery.HasValue && form.EstimatedDelivery.Value < DateTime.Now)
                ModelState.AddModelError(nameof(form.EstimatedDelivery), "موعد التسليم يجب أن يكون في المستقبل.");
        }

        private async Task LoadFormListsAsync(int companyId, int? warehouseId, bool includeDrivers = false)
        {
            var companies = await _unitOfWork.Companies.Query().AsNoTracking()
                .Where(c => CompanyScope == null || c.Id == CompanyScope)
                .OrderBy(c => c.Name)
                .ToListAsync();
            ViewBag.Companies = new SelectList(companies, nameof(Company.Id), nameof(Company.Name), companyId);

            // All warehouses are sent with their company id; the page filters them by the selected company
            ViewBag.Warehouses = await _unitOfWork.Warehouses.Query().AsNoTracking()
                .Where(w => CompanyScope == null || w.CompanyId == CompanyScope)
                .OrderBy(w => w.Name)
                .ToListAsync();

            if (includeDrivers)
            {
                var drivers = (await _userManager.GetUsersInRoleAsync(Roles.Driver))
                    .Where(d => d.CompanyId == null || d.CompanyId == companyId)
                    .OrderBy(d => d.DisplayName)
                    .ToList();

                var driverIds = drivers.Select(d => d.Id).ToList();
                var activeLoads = await _unitOfWork.Shipments.Query().AsNoTracking()
                    .Where(s => s.DriverId != null && driverIds.Contains(s.DriverId) &&
                                (s.Status == ShipmentStatus.Dispatched || s.Status == ShipmentStatus.InTransit))
                    .GroupBy(s => s.DriverId!)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.Key, x => x.Count);

                ViewBag.Drivers = drivers.Select(d => new SelectListItem(
                    $"{d.DisplayName} ({(activeLoads.TryGetValue(d.Id, out var c) ? c : 0)} شحنة نشطة)", d.Id)).ToList();
            }
        }

        private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
    }
}

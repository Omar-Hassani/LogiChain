using LogiChain.Helpers;
using LogiChain.Interfaces;
using LogiChain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class WarehouseController : AppController
    {
        private const string FormFields = nameof(Warehouse.Name) + "," + nameof(Warehouse.Address) + "," +
                                          nameof(Warehouse.MaxCapacity) + "," + nameof(Warehouse.CompanyId);

        private readonly IUnitOfWork _unitOfWork;
        private readonly IShipmentService _shipmentService;

        public WarehouseController(IUnitOfWork unitOfWork, IShipmentService shipmentService)
        {
            _unitOfWork = unitOfWork;
            _shipmentService = shipmentService;
        }

        public async Task<IActionResult> Index()
        {
            var warehouses = await _unitOfWork.Warehouses.Query().AsNoTracking()
                .Include(w => w.Company)
                .OrderBy(w => w.Company!.Name).ThenBy(w => w.Name)
                .ToListAsync();
            return View(warehouses);
        }

        public async Task<IActionResult> Create()
        {
            await LoadCompaniesAsync(null);
            return View(new Warehouse());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(FormFields)] Warehouse warehouse)
        {
            await ValidateCompanyAsync(warehouse.CompanyId);
            if (!ModelState.IsValid)
            {
                await LoadCompaniesAsync(warehouse.CompanyId);
                return View(warehouse);
            }

            warehouse.CurrentCapacity = 0;
            await _unitOfWork.Warehouses.AddAsync(warehouse);
            await _unitOfWork.CompleteAsync();

            NotifySuccess($"تمت إضافة المستودع «{warehouse.Name}».");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var warehouse = await _unitOfWork.Warehouses.GetByIdAsync(id);
            if (warehouse == null) return NotFound();

            await LoadCompaniesAsync(warehouse.CompanyId);
            return View(warehouse);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind(FormFields)] Warehouse input)
        {
            var warehouse = await _unitOfWork.Warehouses.GetByIdAsync(id);
            if (warehouse == null) return NotFound();

            await ValidateCompanyAsync(input.CompanyId);

            if (input.CompanyId != warehouse.CompanyId &&
                await _unitOfWork.Shipments.AnyAsync(s => s.WarehouseId == id))
            {
                ModelState.AddModelError(nameof(input.CompanyId), "لا يمكن نقل مستودع يحتوي على شحنات إلى شركة أخرى.");
            }

            if (input.MaxCapacity < warehouse.CurrentCapacity)
                ModelState.AddModelError(nameof(input.MaxCapacity),
                    $"الحمولة الحالية {warehouse.CurrentCapacity:N2} كغ أكبر من السعة الجديدة.");

            if (!ModelState.IsValid)
            {
                input.Id = id;
                input.CurrentCapacity = warehouse.CurrentCapacity;
                await LoadCompaniesAsync(input.CompanyId);
                return View(input);
            }

            warehouse.Name = input.Name.Trim();
            warehouse.Address = input.Address.Trim();
            warehouse.MaxCapacity = input.MaxCapacity;
            warehouse.CompanyId = input.CompanyId;
            await _unitOfWork.CompleteAsync();
            await _shipmentService.RecalculateWarehouseLoadAsync(id);

            NotifySuccess("تم حفظ بيانات المستودع.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var warehouse = await _unitOfWork.Warehouses.GetByIdAsync(id);
            if (warehouse == null) return NotFound();

            if (await _unitOfWork.Shipments.AnyAsync(s => s.WarehouseId == id))
            {
                NotifyError($"لا يمكن حذف «{warehouse.Name}» لأنه مرتبط بشحنات. انقل الشحنات أولاً.");
                return RedirectToAction(nameof(Index));
            }

            _unitOfWork.Warehouses.Delete(warehouse);
            await _unitOfWork.CompleteAsync();

            NotifySuccess($"تم حذف المستودع «{warehouse.Name}».");
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateCompanyAsync(int companyId)
        {
            if (!await _unitOfWork.Companies.AnyAsync(c => c.Id == companyId))
                ModelState.AddModelError(nameof(Warehouse.CompanyId), "اختر الشركة المالكة.");
        }

        private async Task LoadCompaniesAsync(int? selected)
        {
            var companies = await _unitOfWork.Companies.GetAllAsync();
            ViewBag.Companies = new SelectList(companies.OrderBy(c => c.Name), nameof(Company.Id), nameof(Company.Name), selected);
        }
    }
}

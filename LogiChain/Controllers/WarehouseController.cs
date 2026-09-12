using LogiChain.Interfaces;
using LogiChain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LogiChain.Controllers
{
    [Authorize(Roles = "Admin")] // حماية كاملة للأدمن فقط
    public class WarehouseController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public WarehouseController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // 1. عرض قائمة المستودعات (Index)
        public async Task<IActionResult> Index()
        {
            var warehouses = await _unitOfWork.Warehouses.GetAllAsync();
            return View(warehouses);
        }

        // 2. شاشة إضافة مستودع جديد - GET
        public async Task<IActionResult> Create()
        {
            var companies = await _unitOfWork.Companies.GetAllAsync();
            ViewBag.CompanyId = new SelectList(companies, "Id", "Name");
            return View();
        }

        // 3. معالجة إضافة مستودع جديد - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Warehouse warehouse)
        {
            if (ModelState.IsValid)
            {
                await _unitOfWork.Warehouses.AddAsync(warehouse);
                await _unitOfWork.CompleteAsync();
                return RedirectToAction(nameof(Index));
            }

            var companies = await _unitOfWork.Companies.GetAllAsync();
            ViewBag.CompanyId = new SelectList(companies, "Id", "Name", warehouse.CompanyId);
            return View(warehouse);
        }

        // 4. شاشة تعديل مستودع - GET
        public async Task<IActionResult> Edit(int id)
        {
            var warehouse = await _unitOfWork.Warehouses.GetByIdAsync(id);
            if (warehouse == null) return NotFound();

            var companies = await _unitOfWork.Companies.GetAllAsync();
            ViewBag.CompanyId = new SelectList(companies, "Id", "Name", warehouse.CompanyId);
            return View(warehouse);
        }

        // 5. معالجة تعديل مستودع - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Warehouse warehouse)
        {
            if (id != warehouse.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _unitOfWork.Warehouses.Update(warehouse);
                await _unitOfWork.CompleteAsync();
                return RedirectToAction(nameof(Index));
            }

            var companies = await _unitOfWork.Companies.GetAllAsync();
            ViewBag.CompanyId = new SelectList(companies, "Id", "Name", warehouse.CompanyId);
            return View(warehouse);
        }

        // 6. معالجة حذف مستودع - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var warehouse = await _unitOfWork.Warehouses.GetByIdAsync(id);
            if (warehouse == null) return NotFound();

            _unitOfWork.Warehouses.Delete(warehouse);
            await _unitOfWork.CompleteAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
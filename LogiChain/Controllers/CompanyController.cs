using LogiChain.Data;
using LogiChain.Helpers;
using LogiChain.Interfaces;
using LogiChain.Models;
using LogiChain.Models.Enums;
using LogiChain.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class CompanyController : AppController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApplicationDbContext _db;

        public CompanyController(IUnitOfWork unitOfWork, ApplicationDbContext db)
        {
            _unitOfWork = unitOfWork;
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var companies = await _db.Companies.AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CompanyListItemViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    CreatedAt = c.CreatedAt,
                    WarehouseCount = c.Warehouses.Count,
                    ShipmentCount = c.Shipments.Count,
                    ActiveShipmentCount = c.Shipments.Count(s =>
                        s.Status != ShipmentStatus.Delivered && s.Status != ShipmentStatus.Cancelled),
                    EmployeeCount = _db.Users.Count(u => u.CompanyId == c.Id)
                })
                .ToListAsync();

            return View(companies);
        }

        public IActionResult Create() => View(new Company());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(nameof(Company.Name))] Company company)
        {
            if (await _unitOfWork.Companies.AnyAsync(c => c.Name == company.Name.Trim()))
                ModelState.AddModelError(nameof(company.Name), "توجد شركة بهذا الاسم مسبقاً.");

            if (!ModelState.IsValid) return View(company);

            company.Name = company.Name.Trim();
            await _unitOfWork.Companies.AddAsync(company);
            await _unitOfWork.CompleteAsync();

            NotifySuccess($"تمت إضافة الشركة «{company.Name}».");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var company = await _unitOfWork.Companies.GetByIdAsync(id);
            return company == null ? NotFound() : View(company);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind(nameof(Company.Id), nameof(Company.Name))] Company input)
        {
            if (id != input.Id) return BadRequest();

            // Load the stored entity: posting the whole object used to regenerate ApiKey and reset CreatedAt
            var company = await _unitOfWork.Companies.GetByIdAsync(id);
            if (company == null) return NotFound();

            if (await _unitOfWork.Companies.AnyAsync(c => c.Id != id && c.Name == input.Name.Trim()))
                ModelState.AddModelError(nameof(input.Name), "توجد شركة بهذا الاسم مسبقاً.");

            if (!ModelState.IsValid)
            {
                input.ApiKey = company.ApiKey;
                input.CreatedAt = company.CreatedAt;
                return View(input);
            }

            company.Name = input.Name.Trim();
            await _unitOfWork.CompleteAsync();

            NotifySuccess("تم حفظ بيانات الشركة.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var company = await _unitOfWork.Companies.GetByIdAsync(id);
            if (company == null) return NotFound();

            if (await _unitOfWork.Shipments.AnyAsync(s => s.CompanyId == id))
            {
                NotifyError($"لا يمكن حذف «{company.Name}» لأن لديها شحنات مسجلة. يمكنك الاحتفاظ بها للأرشيف.");
                return RedirectToAction(nameof(Index));
            }

            _unitOfWork.Companies.Delete(company);
            await _unitOfWork.CompleteAsync();

            NotifySuccess($"تم حذف الشركة «{company.Name}» ومستودعاتها.");
            return RedirectToAction(nameof(Index));
        }
    }
}

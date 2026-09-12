using LogiChain.Interfaces;
using LogiChain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LogiChain.Controllers
{
    [Authorize(Roles = "Admin")] // حماية كاملة للأدمن فقط
    public class CompanyController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        // حقن الـ Unit of Work في المشيد
        public CompanyController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // 1. عرض قائمة الشركات (Index)
        public async Task<IActionResult> Index()
        {
            var companies = await _unitOfWork.Companies.GetAllAsync();
            return View(companies);
        }

        // 2. شاشة إضافة شركة جديدة - GET
        public IActionResult Create()
        {
            return View();
        }

        // 3. معالجة إضافة شركة جديدة - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Company company)
        {
            if (ModelState.IsValid)
            {
                await _unitOfWork.Companies.AddAsync(company);
                await _unitOfWork.CompleteAsync(); // حفظ التغييرات في قاعدة البيانات
                return RedirectToAction(nameof(Index));
            }
            return View(company);
        }

        // 4. شاشة تعديل شركة - GET
        public async Task<IActionResult> Edit(int id)
        {
            var company = await _unitOfWork.Companies.GetByIdAsync(id);
            if (company == null) return NotFound();

            return View(company);
        }

        // 5. معالجة تعديل شركة - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Company company)
        {
            if (id != company.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _unitOfWork.Companies.Update(company);
                await _unitOfWork.CompleteAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(company);
        }

        // 6. معالجة حذف شركة - POST (أكثر أماناً من الـ GET)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var company = await _unitOfWork.Companies.GetByIdAsync(id);
            if (company == null) return NotFound();

            _unitOfWork.Companies.Delete(company);
            await _unitOfWork.CompleteAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
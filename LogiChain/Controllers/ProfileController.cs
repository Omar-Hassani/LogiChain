using LogiChain.Interfaces;
using LogiChain.Models;
using LogiChain.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LogiChain.Controllers
{
    [Authorize]
    public class ProfileController : AppController
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IUnitOfWork _unitOfWork;

        public ProfileController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IUnitOfWork unitOfWork)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _unitOfWork = unitOfWork;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            await LoadCompanyAsync(user);
            ViewBag.User = user;
            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            await LoadCompanyAsync(user);
            ViewBag.User = user;

            if (!ModelState.IsValid) return View(model);

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Code == "PasswordMismatch"
                        ? "كلمة المرور الحالية غير صحيحة."
                        : error.Description);
                }
                return View(model);
            }

            await _signInManager.RefreshSignInAsync(user);
            NotifySuccess("تم تغيير كلمة المرور بنجاح.");
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadCompanyAsync(ApplicationUser user)
        {
            if (user.CompanyId.HasValue && user.Company == null)
                user.Company = await _unitOfWork.Companies.GetByIdAsync(user.CompanyId.Value);
        }
    }
}

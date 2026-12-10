using LogiChain.Helpers;
using LogiChain.Interfaces;
using LogiChain.Models;
using LogiChain.Models.Enums;
using LogiChain.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Controllers
{
    // Public registration is disabled: accounts are created here by an administrator
    [Authorize(Roles = Roles.Admin)]
    public class UsersController : AppController
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUnitOfWork _unitOfWork;

        public UsersController(UserManager<ApplicationUser> userManager, IUnitOfWork unitOfWork)
        {
            _userManager = userManager;
            _unitOfWork = unitOfWork;
        }

        public async Task<IActionResult> Index(string? role)
        {
            var users = await _userManager.Users.AsNoTracking()
                .Include(u => u.Company)
                .OrderBy(u => u.FullName)
                .ToListAsync();

            var activeLoads = await _unitOfWork.Shipments.Query().AsNoTracking()
                .Where(s => s.DriverId != null &&
                            (s.Status == ShipmentStatus.Dispatched || s.Status == ShipmentStatus.InTransit || s.Status == ShipmentStatus.Delayed))
                .GroupBy(s => s.DriverId!)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            var items = new List<UserListItemViewModel>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                items.Add(new UserListItemViewModel
                {
                    Id = user.Id,
                    FullName = user.DisplayName,
                    Email = user.Email ?? "",
                    PhoneNumber = user.PhoneNumber,
                    Role = roles.FirstOrDefault(),
                    CompanyName = user.Company?.Name,
                    IsLocked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow,
                    ActiveShipments = activeLoads.TryGetValue(user.Id, out var c) ? c : 0
                });
            }

            ViewBag.Role = role;
            if (!string.IsNullOrEmpty(role))
                items = items.Where(i => i.Role == role).ToList();

            return View(items);
        }

        public async Task<IActionResult> Create()
        {
            await LoadListsAsync(null, Roles.Dispatcher);
            return View(new UserCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserCreateViewModel model)
        {
            ValidateRole(model.Role, model.CompanyId);

            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email.Trim(),
                    Email = model.Email.Trim(),
                    EmailConfirmed = true,
                    FullName = model.FullName.Trim(),
                    PhoneNumber = model.PhoneNumber?.Trim(),
                    CompanyId = model.Role == Roles.Admin ? null : model.CompanyId
                };

                var result = await _userManager.CreateAsync(user, model.Password);
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, model.Role);
                    NotifySuccess($"تم إنشاء حساب «{user.FullName}» بدور {Roles.DisplayName(model.Role)}.");
                    return RedirectToAction(nameof(Index));
                }
                AddIdentityErrors(result);
            }

            await LoadListsAsync(model.CompanyId, model.Role);
            return View(model);
        }

        public async Task<IActionResult> Edit(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var model = new UserEditViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber,
                Role = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? Roles.Dispatcher,
                CompanyId = user.CompanyId
            };

            await LoadListsAsync(model.CompanyId, model.Role);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, UserEditViewModel model)
        {
            if (id != model.Id) return BadRequest();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            ValidateRole(model.Role, model.CompanyId);

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (user.Id == User.GetUserId() && model.Role != Roles.Admin)
                ModelState.AddModelError(nameof(model.Role), "لا يمكنك إزالة صلاحية المدير عن حسابك.");

            if (ModelState.IsValid)
            {
                user.FullName = model.FullName.Trim();
                user.PhoneNumber = model.PhoneNumber?.Trim();
                user.CompanyId = model.Role == Roles.Admin ? null : model.CompanyId;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded && !currentRoles.SequenceEqual(new[] { model.Role }))
                {
                    await _userManager.RemoveFromRolesAsync(user, currentRoles);
                    result = await _userManager.AddToRoleAsync(user, model.Role);
                }

                if (result.Succeeded && !string.IsNullOrEmpty(model.NewPassword))
                {
                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
                }

                if (result.Succeeded)
                {
                    // Force the user's cookie to pick up the new role/company on next request
                    await _userManager.UpdateSecurityStampAsync(user);
                    NotifySuccess($"تم حفظ بيانات «{user.FullName}».");
                    return RedirectToAction(nameof(Index));
                }
                AddIdentityErrors(result);
            }

            model.Email = user.Email ?? "";
            await LoadListsAsync(model.CompanyId, model.Role);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLock(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (user.Id == User.GetUserId())
            {
                NotifyError("لا يمكنك إيقاف حسابك الشخصي.");
                return RedirectToAction(nameof(Index));
            }

            var locked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;
            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, locked ? null : DateTimeOffset.MaxValue);
            await _userManager.UpdateSecurityStampAsync(user);

            NotifySuccess(locked ? $"تم تفعيل حساب «{user.DisplayName}»." : $"تم إيقاف حساب «{user.DisplayName}».");
            return RedirectToAction(nameof(Index));
        }

        private void ValidateRole(string role, int? companyId)
        {
            if (!Roles.Names.Contains(role))
                ModelState.AddModelError("Role", "الدور غير صالح.");
            else if (role == Roles.Driver && companyId == null)
                ModelState.AddModelError("CompanyId", "يجب ربط السائق بشركة.");
        }

        private void AddIdentityErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                var message = error.Code switch
                {
                    "DuplicateUserName" or "DuplicateEmail" => "هذا البريد الإلكتروني مستخدم مسبقاً.",
                    "PasswordTooShort" => "كلمة المرور قصيرة جداً.",
                    "PasswordRequiresDigit" => "يجب أن تحتوي كلمة المرور على رقم واحد على الأقل.",
                    "PasswordRequiresLower" => "يجب أن تحتوي كلمة المرور على حرف صغير.",
                    "PasswordRequiresUpper" => "يجب أن تحتوي كلمة المرور على حرف كبير.",
                    _ => error.Description
                };
                ModelState.AddModelError(string.Empty, message);
            }
        }

        private async Task LoadListsAsync(int? companyId, string role)
        {
            var companies = await _unitOfWork.Companies.GetAllAsync();
            ViewBag.Companies = new SelectList(companies.OrderBy(c => c.Name), nameof(Company.Id), nameof(Company.Name), companyId);
            ViewBag.Roles = Roles.Names.Select(r => new SelectListItem(Roles.DisplayName(r), r, r == role)).ToList();
        }
    }
}

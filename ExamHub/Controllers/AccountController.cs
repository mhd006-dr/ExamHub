using ExamHub.Data;
using ExamHub.Models;
using ExamHub.Models.Enums;
using ExamHub.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ExamHub.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUsers> _userManager;
    private readonly SignInManager<ApplicationUsers> _signInManager;

    public AccountController(
        ApplicationDbContext context,
        UserManager<ApplicationUsers> userManager,
        SignInManager<ApplicationUsers> signInManager)
    {
        _context = context;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToDashboardByRole();
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedEmail = model.Email.Trim();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);

        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "البريد الإلكتروني أو كلمة المرور غير صحيحة.");
            return View(model);
        }

        if (!user.isActive)
        {
            ModelState.AddModelError(string.Empty, "هذا الحساب موقوف حالياً. يرجى مراجعة إدارة المنصة.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user.UserName!,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "البريد الإلكتروني أو كلمة المرور غير صحيحة.");
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }
        TempData["SuccessMessage"] = "تم تسجيل الدخول بنجاح.";
        return RedirectToDashboardByRole(user.userRole);
    }

    [HttpGet]
    public async Task<IActionResult> Register(string? tab = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToDashboardByRole();
        }

        var activeTab = string.Equals(tab, "Teacher", StringComparison.OrdinalIgnoreCase)
            ? "Teacher"
            : "Student";

        var model = new RegisterViewModel
        {
            ActiveTab = activeTab,
            Specializations = await LoadActiveSpecializationsAsync()
        };
    //   TempData["InfoMessage"] = "تم إنشاء الحساب بنجاح.";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        model.ActiveTab = string.Equals(model.ActiveTab, "Teacher", StringComparison.OrdinalIgnoreCase)
            ? "Teacher"
            : "Student";

        var isTeacher = model.ActiveTab == "Teacher";

        if (isTeacher)
        {
            if (string.IsNullOrWhiteSpace(model.InviteCode))
            {
                ModelState.AddModelError(nameof(model.InviteCode), "كود الدعوة مطلوب لتسجيل حساب معلم.");
            }

            if (!model.SpecializationId.HasValue || model.SpecializationId.Value <= 0)
            {
                ModelState.AddModelError(nameof(model.SpecializationId), "يرجى اختيار التخصص.");
            }
        }

        if (!ModelState.IsValid)
        {
            model.Specializations = await LoadActiveSpecializationsAsync(model.SpecializationId);
            return View(model);
        }

        var email = model.Email.Trim();
        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "هذا البريد الإلكتروني مسجل مسبقاً.");
            model.Specializations = await LoadActiveSpecializationsAsync(model.SpecializationId);
            return View(model);
        }

        TeacherInviteCode? inviteCodeEntity = null;

        if (isTeacher)
        {
            var normalizedCode = model.InviteCode!.Trim().ToUpperInvariant();
            inviteCodeEntity = await _context.TeacherInviteCodes
                .FirstOrDefaultAsync(c => c.Code.ToUpper() == normalizedCode);

            if (inviteCodeEntity is null)
            {
                ModelState.AddModelError(nameof(model.InviteCode), "كود الدعوة غير صحيح.");
            }
            else if (inviteCodeEntity.IsUsed)
            {
                ModelState.AddModelError(nameof(model.InviteCode), "تم استخدام كود الدعوة هذا مسبقاً.");
            }
            else if (inviteCodeEntity.ExpiresAt.HasValue && inviteCodeEntity.ExpiresAt.Value <= DateTime.UtcNow)
            {
                ModelState.AddModelError(nameof(model.InviteCode), "انتهت صلاحية كود الدعوة.");
            }

            var specializationExists = await _context.Specializations
                .AnyAsync(s => s.Id == model.SpecializationId!.Value && s.IsActive);

            if (!specializationExists)
            {
                ModelState.AddModelError(nameof(model.SpecializationId), "التخصص المختار غير متاح حالياً.");
            }

            if (!ModelState.IsValid)
            {
                model.Specializations = await LoadActiveSpecializationsAsync(model.SpecializationId);
                return View(model);
            }
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var newUser = new ApplicationUsers
        {
            UserName = email,
            Email = email,
            fullName = model.FullName.Trim(),
            userRole = isTeacher ? UserRole.Teacher : UserRole.Student,
            SpecializationId = isTeacher ? model.SpecializationId : null,
            isActive = true,
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(newUser, model.Password);
        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync();
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            model.Specializations = await LoadActiveSpecializationsAsync(model.SpecializationId);
            return View(model);
        }

        var roleName = isTeacher ? UserRole.Teacher.ToString() : UserRole.Student.ToString();
        var roleResult = await _userManager.AddToRoleAsync(newUser, roleName);
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync();
            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            model.Specializations = await LoadActiveSpecializationsAsync(model.SpecializationId);
            return View(model);
        }

        if (isTeacher && inviteCodeEntity is not null)
        {
            inviteCodeEntity.IsUsed = true;
            inviteCodeEntity.UsedAt = DateTime.UtcNow;
            inviteCodeEntity.UsedByTeacherId = newUser.Id;
            await _context.SaveChangesAsync();
        }

        await transaction.CommitAsync();

        await _signInManager.SignInAsync(newUser, isPersistent: false);

        return isTeacher
            ? RedirectToAction("Index", "Teacher")
            : RedirectToAction("Index", "Student");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task<IEnumerable<SelectListItem>> LoadActiveSpecializationsAsync(int? selectedId = null)
    {
        return await _context.Specializations
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.Name,
                Selected = selectedId.HasValue && s.Id == selectedId.Value
            })
            .ToListAsync();
    }

    private IActionResult RedirectToDashboardByRole(UserRole? role = null)
    {
        if (role == UserRole.Admin || User.IsInRole(UserRole.Admin.ToString()))
        {
            return RedirectToAction("Index", "Admin");
        }

        if (role == UserRole.Teacher || User.IsInRole(UserRole.Teacher.ToString()))
        {
            return RedirectToAction("Index", "Teacher");
        }

        return RedirectToAction("Index", "Student");
    }
}
using ExamHub.Data;
using ExamHub.Models.Enums;
using ExamHub.Models;
using ExamHub.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace ExamHub.Controllers;

[Authorize(Roles = nameof(UserRole.Admin))]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUsers> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<ApplicationUsers> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var now = DateTime.UtcNow;

        var model = new AdminDashboardViewModel
        {
            TotalSpecializations = await _context.Specializations.CountAsync(),
            ActiveSpecializations = await _context.Specializations.CountAsync(s => s.IsActive),
            TotalTeachers = await _context.Users.CountAsync(u => u.userRole == UserRole.Teacher),
            TotalStudents = await _context.Users.CountAsync(u => u.userRole == UserRole.Student),
            TotalExams = await _context.Exams.CountAsync(),
            PublishedExams = await _context.Exams.CountAsync(e => e.Status == ExamStatus.Published),
            AvailableInviteCodes = await _context.TeacherInviteCodes.CountAsync(c =>
                !c.IsUsed && (!c.ExpiresAt.HasValue || c.ExpiresAt.Value > now))
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Specializations(string? search, string statusFilter = "All")
    {
        var query = _context.Specializations.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s =>
                s.Name.Contains(term) ||
                (s.Description != null && s.Description.Contains(term)));
        }

        if (string.Equals(statusFilter, "Active", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(s => s.IsActive);
            statusFilter = "Active";
        }
        else if (string.Equals(statusFilter, "Inactive", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(s => !s.IsActive);
            statusFilter = "Inactive";
        }
        else
        {
            statusFilter = "All";
        }

        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new SpecializationItemViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                IsActive = s.IsActive,
                CreatedAt = s.CreatedAt,
                TeachersCount = s.Teachers.Count,
                QuestionsCount = s.QuestionBankItems.Count,
                ExamsCount = s.Exams.Count
            })
            .ToListAsync();

        var viewModel = new SpecializationIndexViewModel
        {
            SearchTerm = search,
            StatusFilter = statusFilter,
            Items = items,
            FormModel = new SpecializationFormViewModel { IsActive = true }
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSpecialization(
        [Bind(Prefix = "FormModel")] SpecializationFormViewModel formModel,
        string? search,
        string statusFilter = "All")
    {
        var trimmedName = formModel.Name?.Trim() ?? string.Empty;
        var trimmedDesc = string.IsNullOrWhiteSpace(formModel.Description)
            ? null
            : formModel.Description.Trim();

        if (string.IsNullOrWhiteSpace(trimmedName))
        {
            ModelState.AddModelError($"{nameof(SpecializationIndexViewModel.FormModel)}.{nameof(SpecializationFormViewModel.Name)}", "اسم التخصص مطلوب.");
        }

        if (ModelState.IsValid)
        {
            var duplicateExists = await _context.Specializations.AnyAsync(s =>
                s.Name.ToLower() == trimmedName.ToLower() &&
                (!formModel.Id.HasValue || formModel.Id.Value == 0 || s.Id != formModel.Id.Value));

            if (duplicateExists)
            {
                ModelState.AddModelError($"{nameof(SpecializationIndexViewModel.FormModel)}.{nameof(SpecializationFormViewModel.Name)}", "يوجد تخصص بهذا الاسم مسبقاً.");
            }
        }

        if (!ModelState.IsValid)
        {
            TempData["ReopenSpecializationModal"] = "true";
            return await BuildSpecializationsViewWithErrorsAsync(formModel, search, statusFilter);
        }

        if (!formModel.Id.HasValue || formModel.Id.Value == 0)
        {
            var specialization = new Models.Specialization
            {
                Name = trimmedName,
                Description = trimmedDesc,
                IsActive = formModel.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.Specializations.Add(specialization);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "تمت إضافة التخصص بنجاح.";
        }
        else
        {
            var existing = await _context.Specializations.FindAsync(formModel.Id.Value);
            if (existing is null)
            {
                TempData["ErrorMessage"] = "التخصص المطلوب تعديله غير موجود.";
                return RedirectToAction(nameof(Specializations), new { search, statusFilter });
            }

            existing.Name = trimmedName;
            existing.Description = trimmedDesc;
            existing.IsActive = formModel.IsActive;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "تم تحديث بيانات التخصص بنجاح.";
        }

        return RedirectToAction(nameof(Specializations), new { search, statusFilter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSpecialization(int id, string? search, string statusFilter = "All")
    {
        var specialization = await _context.Specializations
            .Include(s => s.Teachers)
            .Include(s => s.QuestionBankItems)
            .Include(s => s.Exams)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (specialization is null)
        {
            TempData["ErrorMessage"] = "التخصص غير موجود.";
            return RedirectToAction(nameof(Specializations), new { search, statusFilter });
        }

        if (specialization.Teachers.Any() || specialization.QuestionBankItems.Any() || specialization.Exams.Any())
        {
            TempData["ErrorMessage"] = "لا يمكن حذف التخصص لارتباطه بمدرسين أو أسئلة أو اختبارات. يمكنك تعطيل حالته بدلاً من حذفه.";
            return RedirectToAction(nameof(Specializations), new { search, statusFilter });
        }

        _context.Specializations.Remove(specialization);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "تم حذف التخصص بنجاح.";
        return RedirectToAction(nameof(Specializations), new { search, statusFilter });
    }

    private async Task<IActionResult> BuildSpecializationsViewWithErrorsAsync(
        SpecializationFormViewModel formModel,
        string? search,
        string statusFilter)
    {
        var query = _context.Specializations.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s =>
                s.Name.Contains(term) ||
                (s.Description != null && s.Description.Contains(term)));
        }

        if (string.Equals(statusFilter, "Active", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(s => s.IsActive);
        }
        else if (string.Equals(statusFilter, "Inactive", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(s => !s.IsActive);
        }

        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new SpecializationItemViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                IsActive = s.IsActive,
                CreatedAt = s.CreatedAt,
                TeachersCount = s.Teachers.Count,
                QuestionsCount = s.QuestionBankItems.Count,
                ExamsCount = s.Exams.Count
            })
            .ToListAsync();

        var vm = new SpecializationIndexViewModel
        {
            SearchTerm = search,
            StatusFilter = statusFilter,
            Items = items,
            FormModel = formModel
        };

        return View(nameof(Specializations), vm);
    }

    [HttpGet]
    public async Task<IActionResult> InviteCodes(string? search, string statusFilter = "All")
    {
        var vm = await BuildInviteCodeIndexViewModelAsync(
            search,
            statusFilter,
            expiryOption: "None",
            customExpiresAt: null,
            newlyGeneratedCode: TempData["NewlyGeneratedCode"] as string);

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateInviteCode(
        string expiryOption = "None",
        DateTime? customExpiresAt = null,
        string? search = null,
        string statusFilter = "All")
    {
        DateTime? expiresAtUtc = null;
        var now = DateTime.UtcNow;

        switch (expiryOption)
        {
            case "None":
                expiresAtUtc = null;
                break;
            case "7":
                expiresAtUtc = now.AddDays(7);
                break;
            case "14":
                expiresAtUtc = now.AddDays(14);
                break;
            case "30":
                expiresAtUtc = now.AddDays(30);
                break;
            case "Custom":
                if (!customExpiresAt.HasValue)
                {
                    ModelState.AddModelError(nameof(InviteCodeIndexViewModel.CustomExpiresAt), "يرجى تحديد تاريخ انتهاء الصلاحية.");
                }
                else
                {
                    var endOfSelectedDayUtc = DateTime.SpecifyKind(customExpiresAt.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
                    if (endOfSelectedDayUtc <= now)
                    {
                        ModelState.AddModelError(nameof(InviteCodeIndexViewModel.CustomExpiresAt), "يجب أن يكون تاريخ الانتهاء في المستقبل.");
                    }
                    else
                    {
                        expiresAtUtc = endOfSelectedDayUtc;
                    }
                }
                break;
            default:
                expiryOption = "None";
                expiresAtUtc = null;
                break;
        }

        if (!ModelState.IsValid)
        {
            var invalidVm = await BuildInviteCodeIndexViewModelAsync(search, statusFilter, expiryOption, customExpiresAt, null);
            return View(nameof(InviteCodes), invalidVm);
        }

        var adminId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(adminId))
        {
            TempData["ErrorMessage"] = "تعذر تحديد هوية المدير الحالي.";
            return RedirectToAction(nameof(InviteCodes), new { search, statusFilter });
        }

        var uniqueCode = await GenerateUniqueInviteCodeAsync();

        var inviteCode = new Models.TeacherInviteCode
        {
            Code = uniqueCode,
            IsUsed = false,
            CreatedAt = now,
            ExpiresAt = expiresAtUtc,
            CreatedByAdminId = adminId
        };

        _context.TeacherInviteCodes.Add(inviteCode);
        await _context.SaveChangesAsync();

        TempData["NewlyGeneratedCode"] = uniqueCode;
        TempData["SuccessMessage"] = $"تم توليد كود الدعوة {uniqueCode} بنجاح.";

        return RedirectToAction(nameof(InviteCodes), new { search, statusFilter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteInviteCode(int id, string? search = null, string statusFilter = "All")
    {
        var inviteCode = await _context.TeacherInviteCodes.FirstOrDefaultAsync(c => c.Id == id);
        if (inviteCode is null)
        {
            TempData["ErrorMessage"] = "كود الدعوة غير موجود.";
            return RedirectToAction(nameof(InviteCodes), new { search, statusFilter });
        }

        if (inviteCode.IsUsed)
        {
            TempData["ErrorMessage"] = "لا يمكن حذف كود دعوة تم استخدامه مسبقاً.";
            return RedirectToAction(nameof(InviteCodes), new { search, statusFilter });
        }

        _context.TeacherInviteCodes.Remove(inviteCode);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "تم حذف كود الدعوة غير المستخدم بنجاح.";
        return RedirectToAction(nameof(InviteCodes), new { search, statusFilter });
    }

    private async Task<string> GenerateUniqueInviteCodeAsync()
    {
        const string allowedChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // بدون 0, O, 1, I, L
        const int segmentLength = 4;

        for (var attempt = 0; attempt < 25; attempt++)
        {
            var part1 = CreateRandomSegment(allowedChars, segmentLength);
            var part2 = CreateRandomSegment(allowedChars, segmentLength);
            var candidate = $"INV-{part1}-{part2}";

            var exists = await _context.TeacherInviteCodes.AnyAsync(c => c.Code == candidate);
            if (!exists)
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("تعذر توليد كود دعوة فريد بعد عدة محاولات.");
    }

    private static string CreateRandomSegment(string alphabet, int length)
    {
        var chars = new char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = alphabet[System.Security.Cryptography.RandomNumberGenerator.GetInt32(alphabet.Length)];
        }
        return new string(chars);
    }

    private async Task<InviteCodeIndexViewModel> BuildInviteCodeIndexViewModelAsync(
        string? search,
        string statusFilter,
        string expiryOption,
        DateTime? customExpiresAt,
        string? newlyGeneratedCode)
    {
        var now = DateTime.UtcNow;

        var allCodesQuery = _context.TeacherInviteCodes.AsNoTracking();

        var availableCount = await allCodesQuery.CountAsync(c =>
            !c.IsUsed && (!c.ExpiresAt.HasValue || c.ExpiresAt.Value > now));

        var usedCount = await allCodesQuery.CountAsync(c => c.IsUsed);

        var expiredCount = await allCodesQuery.CountAsync(c =>
            !c.IsUsed && c.ExpiresAt.HasValue && c.ExpiresAt.Value <= now);

        var filteredQuery = _context.TeacherInviteCodes
            .AsNoTracking()
            .Include(c => c.CreatedByAdmin)
            .Include(c => c.UsedByTeacher)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filteredQuery = filteredQuery.Where(c =>
                c.Code.Contains(term) ||
                (c.UsedByTeacher != null && (c.UsedByTeacher.fullName.Contains(term) || (c.UsedByTeacher.Email != null && c.UsedByTeacher.Email.Contains(term)))));
        }

        var normalizedFilter = statusFilter switch
        {
            "Available" => "Available",
            "Used" => "Used",
            "Expired" => "Expired",
            _ => "All"
        };

        filteredQuery = normalizedFilter switch
        {
            "Available" => filteredQuery.Where(c => !c.IsUsed && (!c.ExpiresAt.HasValue || c.ExpiresAt.Value > now)),
            "Used" => filteredQuery.Where(c => c.IsUsed),
            "Expired" => filteredQuery.Where(c => !c.IsUsed && c.ExpiresAt.HasValue && c.ExpiresAt.Value <= now),
            _ => filteredQuery
        };

        var items = await filteredQuery
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new InviteCodeItemViewModel
            {
                Id = c.Id,
                Code = c.Code,
                IsUsed = c.IsUsed,
                CreatedAt = c.CreatedAt,
                ExpiresAt = c.ExpiresAt,
                UsedAt = c.UsedAt,
                CreatedByAdminName = c.CreatedByAdmin.fullName,
                UsedByTeacherName = c.UsedByTeacher != null ? c.UsedByTeacher.fullName : null,
                UsedByTeacherEmail = c.UsedByTeacher != null ? c.UsedByTeacher.Email : null
            })
            .ToListAsync();

        return new InviteCodeIndexViewModel
        {
            ExpiryOption = expiryOption,
            CustomExpiresAt = customExpiresAt,
            NewlyGeneratedCode = newlyGeneratedCode,
            SearchTerm = search,
            StatusFilter = normalizedFilter,
            AvailableCount = availableCount,
            UsedCount = usedCount,
            ExpiredCount = expiredCount,
            Items = items
        };
    }

    [HttpGet]
    public async Task<IActionResult> Users(
    string? search,
    string roleFilter = "All",
    string statusFilter = "All")
    {
        var nowQuery = _context.Users.AsNoTracking();

        var totalUsersCount = await nowQuery.CountAsync(u => u.userRole != UserRole.Admin);
        var teachersCount = await nowQuery.CountAsync(u => u.userRole == UserRole.Teacher);
        var studentsCount = await nowQuery.CountAsync(u => u.userRole == UserRole.Student);
        var inactiveUsersCount = await nowQuery.CountAsync(u => u.userRole != UserRole.Admin && !u.isActive);

        var filteredQuery = _context.Users
            .AsNoTracking()
            .Include(u => u.Specialization)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filteredQuery = filteredQuery.Where(u =>
                u.fullName.Contains(term) ||
                (u.Email != null && u.Email.Contains(term)));
        }

        var normalizedRoleFilter = roleFilter switch
        {
            "Teacher" => "Teacher",
            "Student" => "Student",
            _ => "All"
        };

        filteredQuery = normalizedRoleFilter switch
        {
            "Teacher" => filteredQuery.Where(u => u.userRole == UserRole.Teacher),
            "Student" => filteredQuery.Where(u => u.userRole == UserRole.Student),
            _ => filteredQuery
        };

        var normalizedStatusFilter = statusFilter switch
        {
            "Active" => "Active",
            "Inactive" => "Inactive",
            _ => "All"
        };

        filteredQuery = normalizedStatusFilter switch
        {
            "Active" => filteredQuery.Where(u => u.isActive),
            "Inactive" => filteredQuery.Where(u => !u.isActive),
            _ => filteredQuery
        };

        var users = await filteredQuery
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new AdminUserItemViewModel
            {
                Id = u.Id,
                FullName = u.fullName,
                Email = u.Email ?? string.Empty,
                RoleType = u.userRole,
                SpecializationName = u.Specialization != null ? u.Specialization.Name : null,
                IsActive = u.isActive,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        var viewModel = new AdminUserIndexViewModel
        {
            SearchTerm = search,
            RoleFilter = normalizedRoleFilter,
            StatusFilter = normalizedStatusFilter,
            TotalUsersCount = totalUsersCount,
            TeachersCount = teachersCount,
            StudentsCount = studentsCount,
            InactiveUsersCount = inactiveUsersCount,
            Users = users
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserStatus(
        string id,
        string? search = null,
        string roleFilter = "All",
        string statusFilter = "All")
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            TempData["ErrorMessage"] = "معرّف المستخدم غير صالح.";
            return RedirectToAction(nameof(Users), new { search, roleFilter, statusFilter });
        }

        var currentAdminId = _userManager.GetUserId(User);
        if (id == currentAdminId)
        {
            TempData["ErrorMessage"] = "لا يمكنك إيقاف حسابك الشخصي.";
            return RedirectToAction(nameof(Users), new { search, roleFilter, statusFilter });
        }

        var targetUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (targetUser is null)
        {
            TempData["ErrorMessage"] = "المستخدم المطلوب غير موجود.";
            return RedirectToAction(nameof(Users), new { search, roleFilter, statusFilter });
        }

        if (targetUser.userRole == UserRole.Admin)
        {
            TempData["ErrorMessage"] = "لا يمكن تغيير حالة حساب مدير النظام.";
            return RedirectToAction(nameof(Users), new { search, roleFilter, statusFilter });
        }

        targetUser.isActive = !targetUser.isActive;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = targetUser.isActive
            ? $"تم تفعيل حساب «{targetUser.fullName}» بنجاح."
            : $"تم إيقاف حساب «{targetUser.fullName}» بنجاح.";

        return RedirectToAction(nameof(Users), new { search, roleFilter, statusFilter });
    }
}
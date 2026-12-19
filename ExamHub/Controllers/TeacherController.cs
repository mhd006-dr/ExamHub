using ExamHub.Data;
using ExamHub.Models;
using ExamHub.Models.Enums;
using ExamHub.Helpers;
using ExamHub.ViewModels.Teacher;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ExamHub.Controllers;

[Authorize(Roles = nameof(UserRole.Teacher))]
public class TeacherController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUsers> _userManager;

    public TeacherController(
        ApplicationDbContext context,
        UserManager<ApplicationUsers> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        await CloseExpiredExamsForTeacherAsync(teacher.Id);

        var totalQuestions = await _context.QuestionBankItems
            .CountAsync(q => q.TeacherId == teacher.Id);

        var model = new TeacherDashboardViewModel
        {
            SpecializationName = teacher.Specialization?.Name ?? "غير محدد",
            TotalQuestions = totalQuestions,
            ActiveQuestions = totalQuestions,
            DraftExams = await _context.Exams.CountAsync(e => e.TeacherId == teacher.Id && e.Status == ExamStatus.Draft),
            PublishedExams = await _context.Exams.CountAsync(e => e.TeacherId == teacher.Id && e.Status == ExamStatus.Published),
            ClosedExams = await _context.Exams.CountAsync(e => e.TeacherId == teacher.Id && e.Status == ExamStatus.Closed),
            TotalAttempts = await _context.ExamAttempts.CountAsync(a => a.Exam.TeacherId == teacher.Id)
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> QuestionBank(
        string? search,
        string typeFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        var vm = await BuildQuestionBankViewModelAsync(
            teacher,
            search,
            typeFilter,
            CreateDefaultFormModel());

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveQuestion(
        [Bind(Prefix = "FormModel")] QuestionBankFormViewModel formModel,
        string? search,
        string typeFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        if (!teacher.SpecializationId.HasValue)
        {
            TempData["ErrorMessage"] = "حسابك غير مرتبط بتخصص. يرجى مراجعة الإدارة.";
            return RedirectToAction(nameof(QuestionBank));
        }

        formModel.QuestionText = formModel.QuestionText?.Trim() ?? string.Empty;

        List<(string Text, bool IsCorrect)> normalizedOptions = new();

        if (formModel.QuestionType == QuestionType.TrueFalse)
        {
            var trueIsCorrect = formModel.Options.FirstOrDefault()?.IsCorrect == true;
            normalizedOptions.Add(("True", trueIsCorrect));
            normalizedOptions.Add(("False", !trueIsCorrect));
        }
        else
        {
            var validOptions = formModel.Options
                .Where(o => !string.IsNullOrWhiteSpace(o.OptionText))
                .Select(o => (Text: o.OptionText.Trim(), o.IsCorrect))
                .ToList();

            if (validOptions.Count < 2)
            {
                ModelState.AddModelError(string.Empty, "يجب إدخال خيارين على الأقل لسؤال الاختيار من متعدد.");
            }
            else if (validOptions.Count(o => o.IsCorrect) != 1)
            {
                ModelState.AddModelError(string.Empty, "يجب تحديد إجابة صحيحة واحدة فقط.");
            }

            normalizedOptions = validOptions;
        }

        if (!ModelState.IsValid)
        {
            while (formModel.Options.Count < 4)
            {
                formModel.Options.Add(new QuestionOptionFormViewModel());
            }

            TempData["ReopenQuestionModal"] = "true";
            var errorVm = await BuildQuestionBankViewModelAsync(teacher, search, typeFilter, formModel);
            return View(nameof(QuestionBank), errorVm);
        }

        if (!formModel.Id.HasValue || formModel.Id.Value == 0)
        {
            var newQuestion = new QuestionBankItem
            {
                TeacherId = teacher.Id,
                SpecializationId = teacher.SpecializationId.Value,
                QuestionType = formModel.QuestionType,
                QuestionText = formModel.QuestionText,
                DefaultPoints = formModel.DefaultPoints,
                CreatedAt = SyriaTimeHelper.Now,
                Options = normalizedOptions.Select(opt => new QuestionBankOption
                {
                    OptionText = opt.Text,
                    IsCorrect = opt.IsCorrect
                }).ToList()
            };

            _context.QuestionBankItems.Add(newQuestion);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "تمت إضافة السؤال إلى بنك الأسئلة بنجاح.";
        }
        else
        {
            var existingQuestion = await _context.QuestionBankItems
                .Include(q => q.Options)
                .FirstOrDefaultAsync(q => q.Id == formModel.Id.Value && q.TeacherId == teacher.Id);

            if (existingQuestion is null)
            {
                TempData["ErrorMessage"] = "السؤال المطلوب تعديله غير موجود.";
                return RedirectToAction(nameof(QuestionBank), new { search, typeFilter });
            }

            existingQuestion.QuestionType = formModel.QuestionType;
            existingQuestion.QuestionText = formModel.QuestionText;
            existingQuestion.DefaultPoints = formModel.DefaultPoints;

            _context.QuestionBankOptions.RemoveRange(existingQuestion.Options);
            existingQuestion.Options = normalizedOptions.Select(opt => new QuestionBankOption
            {
                OptionText = opt.Text,
                IsCorrect = opt.IsCorrect
            }).ToList();

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "تم تحديث السؤال في بنك الأسئلة بنجاح دون التأثير على الاختبارات المنشورة مسبقاً.";
        }

        return RedirectToAction(nameof(QuestionBank), new { search, typeFilter });
    }

    private async Task<ApplicationUsers?> GetCurrentTeacherAsync()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        return await _context.Users
            .Include(u => u.Specialization)
            .FirstOrDefaultAsync(u => u.Id == userId);
    }

    protected async Task CloseExpiredExamsForTeacherAsync(string teacherId)
    {
        var now = SyriaTimeHelper.Now;
        var candidateExams = await _context.Exams
            .Where(e => e.TeacherId == teacherId && e.Status == ExamStatus.Published)
            .ToListAsync();

        var expiredExams = candidateExams
            .Where(e => SyriaTimeHelper.NormalizeSyria(e.AvailabilityEndTime) <= now)
            .ToList();

        if (expiredExams.Any())
        {
            foreach (var exam in expiredExams)
            {
                exam.Status = ExamStatus.Closed;
            }
            await _context.SaveChangesAsync();
        }
    }

    private static QuestionBankFormViewModel CreateDefaultFormModel()
    {
        return new QuestionBankFormViewModel
        {
            QuestionType = QuestionType.MultipleChoice,
            DefaultPoints = 1,
            Options = new List<QuestionOptionFormViewModel>
            {
                new() { IsCorrect = true },
                new(),
                new(),
                new()
            }
        };
    }

    private async Task<QuestionBankIndexViewModel> BuildQuestionBankViewModelAsync(
        ApplicationUsers teacher,
        string? search,
        string typeFilter,
        QuestionBankFormViewModel formModel)
    {
        var query = _context.QuestionBankItems
            .AsNoTracking()
            .Where(q => q.TeacherId == teacher.Id)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(q => q.QuestionText.Contains(term));
        }

        var normalizedType = typeFilter switch
        {
            "MultipleChoice" => "MultipleChoice",
            "TrueFalse" => "TrueFalse",
            _ => "All"
        };

        query = normalizedType switch
        {
            "MultipleChoice" => query.Where(q => q.QuestionType == QuestionType.MultipleChoice),
            "TrueFalse" => query.Where(q => q.QuestionType == QuestionType.TrueFalse),
            _ => query
        };

        var items = await query
            .OrderByDescending(q => q.CreatedAt)
            .Select(q => new QuestionBankItemViewModel
            {
                Id = q.Id,
                QuestionType = q.QuestionType,
                QuestionText = q.QuestionText,
                DefaultPoints = q.DefaultPoints,
                CreatedAt = q.CreatedAt,
                OptionsCount = q.Options.Count,
                UsedInExamsCount = q.ExamQuestions.Count,
                Options = q.Options
                    .OrderBy(o => o.Id)
                    .Select(o => new QuestionOptionFormViewModel
                    {
                        Id = o.Id,
                        OptionText = o.OptionText,
                        IsCorrect = o.IsCorrect
                    }).ToList()
            })
            .ToListAsync();

        return new QuestionBankIndexViewModel
        {
            SpecializationName = teacher.Specialization?.Name ?? "غير محدد",
            SearchTerm = search,
            TypeFilter = normalizedType,
            Items = items,
            FormModel = formModel
        };
    }

    [HttpGet]
    public async Task<IActionResult> Exams(string? search, string statusFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        await CloseExpiredExamsForTeacherAsync(teacher.Id);

        var vm = await BuildExamIndexViewModelAsync(
            teacher,
            search,
            statusFilter,
            await CreateDefaultExamFormModelAsync());

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveExam(
        [Bind(Prefix = "FormModel")] ExamFormViewModel formModel,
        string? search,
        string statusFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        if (!teacher.SpecializationId.HasValue)
        {
            TempData["ErrorMessage"] = "حسابك غير مرتبط بتخصص. يرجى مراجعة الإدارة.";
            return RedirectToAction(nameof(Exams));
        }

        await CloseExpiredExamsForTeacherAsync(teacher.Id);

        formModel.Title = formModel.Title?.Trim() ?? string.Empty;
        formModel.Description = string.IsNullOrWhiteSpace(formModel.Description) ? null : formModel.Description.Trim();
        formModel.AccessCode = (formModel.AccessCode ?? string.Empty).Trim().ToUpperInvariant();

        var startSyria = SyriaTimeHelper.NormalizeSyria(formModel.AvailabilityStartTime);
        var endSyria = SyriaTimeHelper.NormalizeSyria(formModel.AvailabilityEndTime);

        if (endSyria <= startSyria)
        {
            ModelState.AddModelError($"{nameof(ExamIndexViewModel.FormModel)}.{nameof(ExamFormViewModel.AvailabilityEndTime)}",
                "وقت نهاية الإتاحة يجب أن يكون بعد وقت بداية الإتاحة.");
        }

        if (string.IsNullOrWhiteSpace(formModel.AccessCode))
        {
            formModel.AccessCode = await GenerateUniqueExamAccessCodeAsync();
        }
        else
        {
            var codeExists = await _context.Exams.AnyAsync(e =>
                e.AccessCode == formModel.AccessCode &&
                (!formModel.Id.HasValue || formModel.Id.Value == 0 || e.Id != formModel.Id.Value));

            if (codeExists)
            {
                ModelState.AddModelError($"{nameof(ExamIndexViewModel.FormModel)}.{nameof(ExamFormViewModel.AccessCode)}",
                    "كود الدخول مستخدم مسبقاً في اختبار آخر.");
            }
        }

        Exam? existingExam = null;
        if (formModel.Id.HasValue && formModel.Id.Value > 0)
        {
            existingExam = await _context.Exams
                .FirstOrDefaultAsync(e => e.Id == formModel.Id.Value && e.TeacherId == teacher.Id);

            if (existingExam is null)
            {
                TempData["ErrorMessage"] = "الاختبار المطلوب تعديله غير موجود.";
                return RedirectToAction(nameof(Exams), new { search, statusFilter });
            }

            if (existingExam.Status != ExamStatus.Draft)
            {
                TempData["ErrorMessage"] = "لا يمكن تعديل إعدادات الاختبار بعد نشره أو إغلاقه.";
                return RedirectToAction(nameof(Exams), new { search, statusFilter });
            }

            if (formModel.PassingScore > existingExam.TotalScore)
            {
                ModelState.AddModelError($"{nameof(ExamIndexViewModel.FormModel)}.{nameof(ExamFormViewModel.PassingScore)}",
                    $"درجة النجاح ({formModel.PassingScore}) لا يمكن أن تتجاوز الدرجة الكلية الحالية للاختبار ({existingExam.TotalScore}).");
            }
        }
        else if (formModel.PassingScore > 0)
        {
            ModelState.AddModelError($"{nameof(ExamIndexViewModel.FormModel)}.{nameof(ExamFormViewModel.PassingScore)}",
                "الدرجة الكلية للاختبار حالياً 0؛ أضف أسئلة أولاً ثم حدّد درجة النجاح.");
        }

        if (!ModelState.IsValid)
        {
            TempData["ReopenExamModal"] = "true";
            var errorVm = await BuildExamIndexViewModelAsync(teacher, search, statusFilter, formModel);
            return View(nameof(Exams), errorVm);
        }

        if (existingExam is null)
        {
            var newExam = new Exam
            {
                Title = formModel.Title,
                Description = formModel.Description,
                TeacherId = teacher.Id,
                SpecializationId = teacher.SpecializationId.Value,
                AccessCode = formModel.AccessCode,
                AvailabilityStartTime = startSyria,
                AvailabilityEndTime = endSyria,
                DurationMinutes = formModel.DurationMinutes,
                TotalScore = 0,
                PassingScore = formModel.PassingScore,
                Status = ExamStatus.Draft,
                CreatedAt = SyriaTimeHelper.Now
            };

            _context.Exams.Add(newExam);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"تم إنشاء الاختبار بنجاح بكود الدخول: {newExam.AccessCode}";
        }
        else
        {
            existingExam.Title = formModel.Title;
            existingExam.Description = formModel.Description;
            existingExam.AccessCode = formModel.AccessCode;
            existingExam.AvailabilityStartTime = startSyria;
            existingExam.AvailabilityEndTime = endSyria;
            existingExam.DurationMinutes = formModel.DurationMinutes;
            existingExam.PassingScore = formModel.PassingScore;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "تم تحديث بيانات الاختبار بنجاح.";
        }

        return RedirectToAction(nameof(Exams), new { search, statusFilter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PublishExam(int id, string? search = null, string statusFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        await CloseExpiredExamsForTeacherAsync(teacher.Id);

        var exam = await _context.Exams
            .Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.Id == id && e.TeacherId == teacher.Id);

        if (exam is null)
        {
            TempData["ErrorMessage"] = "الاختبار غير موجود.";
            return RedirectToAction(nameof(Exams), new { search, statusFilter });
        }

        if (exam.Status != ExamStatus.Draft)
        {
            TempData["ErrorMessage"] = "يمكن نشر الاختبارات التي في حالة مسودة فقط.";
            return RedirectToAction(nameof(Exams), new { search, statusFilter });
        }

        var totalScore = exam.Questions.Sum(q => q.Points);
        exam.TotalScore = totalScore;

        if (!exam.Questions.Any() || totalScore <= 0)
        {
            TempData["ErrorMessage"] = "لا يمكن نشر اختبار لا يحتوي على أسئلة أو درجات صالحة.";
            return RedirectToAction(nameof(Exams), new { search, statusFilter });
        }

        if (exam.PassingScore < 0 || exam.PassingScore > totalScore)
        {
            TempData["ErrorMessage"] = $"درجة النجاح يجب أن تكون بين 0 والدرجة الكلية ({totalScore}).";
            return RedirectToAction(nameof(Exams), new { search, statusFilter });
        }

        if (SyriaTimeHelper.NormalizeSyria(exam.AvailabilityEndTime) <= SyriaTimeHelper.Now)
        {
            TempData["ErrorMessage"] = "لا يمكن نشر اختبار انتهت فترة إتاحته بالفعل؛ حدّث وقت النهاية أولاً.";
            return RedirectToAction(nameof(Exams), new { search, statusFilter });
        }

        exam.Status = ExamStatus.Published;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"تم نشر الاختبار «{exam.Title}» وقفل التعديل على أسئلته. كود الدخول: {exam.AccessCode}";
        return RedirectToAction(nameof(Exams), new { search, statusFilter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseExam(int id, string? search = null, string statusFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        var exam = await _context.Exams
            .FirstOrDefaultAsync(e => e.Id == id && e.TeacherId == teacher.Id);

        if (exam is null)
        {
            TempData["ErrorMessage"] = "الاختبار غير موجود.";
            return RedirectToAction(nameof(Exams), new { search, statusFilter });
        }

        if (exam.Status == ExamStatus.Closed)
        {
            TempData["SuccessMessage"] = "الاختبار مغلق بالفعل وكود الدخول متوقف.";
            return RedirectToAction(nameof(Exams), new { search, statusFilter });
        }

        exam.Status = ExamStatus.Closed;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"تم إغلاق الاختبار «{exam.Title}» وإيقاف صلاحية كود الدخول «{exam.AccessCode}».";
        return RedirectToAction(nameof(Exams), new { search, statusFilter });
    }

    private async Task<string> GenerateUniqueExamAccessCodeAsync()
    {
        const string allowedChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        for (var attempt = 0; attempt < 25; attempt++)
        {
            var part1 = CreateRandomSegment(allowedChars, 3);
            var part2 = CreateRandomSegment(allowedChars, 4);
            var candidate = $"{part1}-{part2}";

            var exists = await _context.Exams.AnyAsync(e => e.AccessCode == candidate);
            if (!exists)
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("تعذر توليد كود دخول فريد للاختبار.");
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

    private async Task<ExamFormViewModel> CreateDefaultExamFormModelAsync()
    {
        var nowSyria = SyriaTimeHelper.Now;
        var startSyria = new DateTime(nowSyria.Year, nowSyria.Month, nowSyria.Day, nowSyria.Hour, nowSyria.Minute, 0, DateTimeKind.Unspecified);
        return new ExamFormViewModel
        {
            AccessCode = await GenerateUniqueExamAccessCodeAsync(),
            AvailabilityStartTime = startSyria,
            AvailabilityEndTime = startSyria.AddHours(2),
            DurationMinutes = 30,
            PassingScore = 0
        };
    }

    private async Task<ExamIndexViewModel> BuildExamIndexViewModelAsync(
        ApplicationUsers teacher,
        string? search,
        string statusFilter,
        ExamFormViewModel formModel)
    {
        var query = _context.Exams
            .AsNoTracking()
            .Where(e => e.TeacherId == teacher.Id)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e =>
                e.Title.Contains(term) ||
                e.AccessCode.Contains(term) ||
                (e.Description != null && e.Description.Contains(term)));
        }

        var normalizedFilter = statusFilter switch
        {
            "Draft" => "Draft",
            "Published" => "Published",
            "Closed" => "Closed",
            _ => "All"
        };

        query = normalizedFilter switch
        {
            "Draft" => query.Where(e => e.Status == ExamStatus.Draft),
            "Published" => query.Where(e => e.Status == ExamStatus.Published),
            "Closed" => query.Where(e => e.Status == ExamStatus.Closed),
            _ => query
        };

        var items = await query
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new ExamItemViewModel
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                AccessCode = e.AccessCode,
                AvailabilityStartTime = e.AvailabilityStartTime,
                AvailabilityEndTime = e.AvailabilityEndTime,
                DurationMinutes = e.DurationMinutes,
                TotalScore = e.TotalScore,
                PassingScore = e.PassingScore,
                Status = e.Status,
                CreatedAt = e.CreatedAt,
                QuestionsCount = e.Questions.Count,
                AttemptsCount = e.Attempts.Count
            })
            .ToListAsync();

        return new ExamIndexViewModel
        {
            SpecializationName = teacher.Specialization?.Name ?? "غير محدد",
            SearchTerm = search,
            StatusFilter = normalizedFilter,
            Items = items,
            FormModel = formModel
        };
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteQuestion(
        int id,
        string? search,
        string typeFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        var question = await _context.QuestionBankItems
            .Include(q => q.Options)
            .Include(q => q.ExamQuestions)
            .FirstOrDefaultAsync(q => q.Id == id && q.TeacherId == teacher.Id);

        if (question is null)
        {
            TempData["ErrorMessage"] = "السؤال غير موجود.";
            return RedirectToAction(nameof(QuestionBank), new { search, typeFilter });
        }

        if (question.ExamQuestions.Any())
        {
            TempData["ErrorMessage"] = "لا يمكن حذف هذا السؤال لأنه مرتبط باختبارات سابقة أو حالية.";
            return RedirectToAction(nameof(QuestionBank), new { search, typeFilter });
        }

        _context.QuestionBankOptions.RemoveRange(question.Options);
        _context.QuestionBankItems.Remove(question);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "تم حذف السؤال من بنك الأسئلة بنجاح.";
        return RedirectToAction(nameof(QuestionBank), new { search, typeFilter });
    }

    [HttpGet]
    public async Task<IActionResult> ExamDetails(
        int id,
        string? bankSearch = null,
        string bankTypeFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        await CloseExpiredExamsForTeacherAsync(teacher.Id);

        var vm = await BuildExamDetailsViewModelAsync(teacher, id, bankSearch, bankTypeFilter);
        if (vm is null)
        {
            TempData["ErrorMessage"] = "الاختبار غير موجود.";
            return RedirectToAction(nameof(Exams));
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddQuestionSnapshot(
        int examId,
        int bankQuestionId,
        string? bankSearch = null,
        string bankTypeFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        await CloseExpiredExamsForTeacherAsync(teacher.Id);

        var exam = await _context.Exams
            .Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.Id == examId && e.TeacherId == teacher.Id);

        if (exam is null)
        {
            TempData["ErrorMessage"] = "الاختبار غير موجود.";
            return RedirectToAction(nameof(Exams));
        }

        if (exam.Status != ExamStatus.Draft)
        {
            TempData["ErrorMessage"] = "لا يمكن إضافة أسئلة بعد نشر الاختبار أو إغلاقه.";
            return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
        }

        var bankQuestion = await _context.QuestionBankItems
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == bankQuestionId && q.TeacherId == teacher.Id);

        if (bankQuestion is null)
        {
            TempData["ErrorMessage"] = "السؤال المختار غير موجود في بنك الأسئلة الخاص بك.";
            return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
        }

        var nextOrderIndex = exam.Questions.Any()
            ? exam.Questions.Max(q => q.OrderIndex) + 1
            : 1;

        var snapshot = new ExamQuestion
        {
            ExamId = exam.Id,
            SourceBankQuestionId = bankQuestion.Id,
            QuestionText = bankQuestion.QuestionText,
            QuestionType = bankQuestion.QuestionType,
            Points = bankQuestion.DefaultPoints,
            OrderIndex = nextOrderIndex,
            Options = bankQuestion.Options
                .OrderBy(o => o.Id)
                .Select(o => new ExamQuestionOption
                {
                    OptionText = o.OptionText,
                    IsCorrect = o.IsCorrect
                })
                .ToList()
        };

        _context.ExamQuestions.Add(snapshot);
        await _context.SaveChangesAsync();

        await RecalculateExamTotalScoreAsync(exam);

        TempData["SuccessMessage"] = "تمت إضافة لقطة مستقلة من السؤال إلى الاختبار وتحديث الدرجة الكلية.";
        return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateExamQuestionPoints(
        int examId,
        int examQuestionId,
        decimal points,
        string? bankSearch = null,
        string bankTypeFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        await CloseExpiredExamsForTeacherAsync(teacher.Id);

        var exam = await _context.Exams
            .FirstOrDefaultAsync(e => e.Id == examId && e.TeacherId == teacher.Id);

        if (exam is null)
        {
            TempData["ErrorMessage"] = "الاختبار غير موجود.";
            return RedirectToAction(nameof(Exams));
        }

        if (exam.Status != ExamStatus.Draft)
        {
            TempData["ErrorMessage"] = "لا يمكن تعديل درجات الأسئلة بعد نشر الاختبار أو إغلاقه.";
            return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
        }

        if (points <= 0 || points > 999.99m)
        {
            TempData["ErrorMessage"] = "درجة السؤال يجب أن تكون أكبر من 0 وأقل من 1000.";
            return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
        }

        var examQuestion = await _context.ExamQuestions
            .FirstOrDefaultAsync(q => q.Id == examQuestionId && q.ExamId == exam.Id);

        if (examQuestion is null)
        {
            TempData["ErrorMessage"] = "السؤال غير موجود ضمن الاختبار.";
            return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
        }

        examQuestion.Points = points;
        await _context.SaveChangesAsync();

        await RecalculateExamTotalScoreAsync(exam);

        TempData["SuccessMessage"] = "تم تحديث درجة السؤال وإعادة حساب الدرجة الكلية للاختبار.";
        return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveExamQuestion(
        int examId,
        int examQuestionId,
        string direction,
        string? bankSearch = null,
        string bankTypeFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        await CloseExpiredExamsForTeacherAsync(teacher.Id);

        var exam = await _context.Exams
            .Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.Id == examId && e.TeacherId == teacher.Id);

        if (exam is null)
        {
            TempData["ErrorMessage"] = "الاختبار غير موجود.";
            return RedirectToAction(nameof(Exams));
        }

        if (exam.Status != ExamStatus.Draft)
        {
            TempData["ErrorMessage"] = "لا يمكن إعادة ترتيب الأسئلة بعد نشر الاختبار أو إغلاقه.";
            return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
        }

        var ordered = exam.Questions.OrderBy(q => q.OrderIndex).ThenBy(q => q.Id).ToList();
        var currentIndex = ordered.FindIndex(q => q.Id == examQuestionId);
        if (currentIndex < 0)
        {
            return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
        }

        var targetIndex = direction == "up" ? currentIndex - 1 : currentIndex + 1;
        if (targetIndex < 0 || targetIndex >= ordered.Count)
        {
            return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
        }

        (ordered[currentIndex], ordered[targetIndex]) = (ordered[targetIndex], ordered[currentIndex]);

        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].OrderIndex = i + 1;
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveExamQuestion(
        int examId,
        int examQuestionId,
        string? bankSearch = null,
        string bankTypeFilter = "All")
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        await CloseExpiredExamsForTeacherAsync(teacher.Id);

        var exam = await _context.Exams
            .Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.Id == examId && e.TeacherId == teacher.Id);

        if (exam is null)
        {
            TempData["ErrorMessage"] = "الاختبار غير موجود.";
            return RedirectToAction(nameof(Exams));
        }

        if (exam.Status != ExamStatus.Draft)
        {
            TempData["ErrorMessage"] = "لا يمكن حذف الأسئلة بعد نشر الاختبار أو إغلاقه.";
            return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
        }

        var questionToRemove = await _context.ExamQuestions
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == examQuestionId && q.ExamId == exam.Id);

        if (questionToRemove is null)
        {
            TempData["ErrorMessage"] = "السؤال غير موجود ضمن الاختبار.";
            return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
        }

        _context.ExamQuestionOptions.RemoveRange(questionToRemove.Options);
        _context.ExamQuestions.Remove(questionToRemove);
        await _context.SaveChangesAsync();

        var remaining = await _context.ExamQuestions
            .Where(q => q.ExamId == exam.Id)
            .OrderBy(q => q.OrderIndex)
            .ThenBy(q => q.Id)
            .ToListAsync();

        for (var i = 0; i < remaining.Count; i++)
        {
            remaining[i].OrderIndex = i + 1;
        }

        await _context.SaveChangesAsync();
        await RecalculateExamTotalScoreAsync(exam);

        TempData["SuccessMessage"] = "تمت إزالة السؤال من الاختبار وإعادة حساب الدرجة الكلية.";
        return RedirectToAction(nameof(ExamDetails), new { id = examId, bankSearch, bankTypeFilter });
    }

    private async Task RecalculateExamTotalScoreAsync(Exam exam)
    {
        var totalScore = await _context.ExamQuestions
            .Where(q => q.ExamId == exam.Id)
            .SumAsync(q => (decimal?)q.Points) ?? 0m;

        exam.TotalScore = totalScore;

        if (exam.PassingScore > totalScore)
        {
            exam.PassingScore = totalScore;
        }

        await _context.SaveChangesAsync();
    }

    private async Task<ExamDetailsViewModel?> BuildExamDetailsViewModelAsync(
        ApplicationUsers teacher,
        int examId,
        string? bankSearch,
        string bankTypeFilter)
    {
        var exam = await _context.Exams
            .AsNoTracking()
            .Where(e => e.Id == examId && e.TeacherId == teacher.Id)
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Description,
                SpecializationName = e.Specialization != null ? e.Specialization.Name : (teacher.Specialization != null ? teacher.Specialization.Name : "غير محدد"),
                e.AccessCode,
                e.AvailabilityStartTime,
                e.AvailabilityEndTime,
                e.DurationMinutes,
                e.TotalScore,
                e.PassingScore,
                e.Status,
                AttemptsCount = e.Attempts.Count,
                Questions = e.Questions
                    .OrderBy(q => q.OrderIndex)
                    .ThenBy(q => q.Id)
                    .Select(q => new ExamQuestionSnapshotViewModel
                    {
                        Id = q.Id,
                        SourceBankQuestionId = q.SourceBankQuestionId,
                        QuestionText = q.QuestionText,
                        QuestionType = q.QuestionType,
                        Points = q.Points,
                        OrderIndex = q.OrderIndex,
                        Options = q.Options
                            .OrderBy(o => o.Id)
                            .Select(o => new ExamQuestionOptionSnapshotViewModel
                            {
                                Id = o.Id,
                                OptionText = o.OptionText,
                                IsCorrect = o.IsCorrect
                            })
                            .ToList()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (exam is null)
        {
            return null;
        }

        var addedSourceIds = exam.Questions
            .Where(q => q.SourceBankQuestionId.HasValue)
            .Select(q => q.SourceBankQuestionId!.Value)
            .ToHashSet();

        var bankQuery = _context.QuestionBankItems
            .AsNoTracking()
            .Where(q => q.TeacherId == teacher.Id)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(bankSearch))
        {
            var term = bankSearch.Trim();
            bankQuery = bankQuery.Where(q => q.QuestionText.Contains(term));
        }

        var normalizedFilter = bankTypeFilter switch
        {
            "MultipleChoice" => "MultipleChoice",
            "TrueFalse" => "TrueFalse",
            _ => "All"
        };

        bankQuery = normalizedFilter switch
        {
            "MultipleChoice" => bankQuery.Where(q => q.QuestionType == QuestionType.MultipleChoice),
            "TrueFalse" => bankQuery.Where(q => q.QuestionType == QuestionType.TrueFalse),
            _ => bankQuery
        };

        var availableQuestions = await bankQuery
            .OrderByDescending(q => q.CreatedAt)
            .Select(q => new AvailableBankQuestionViewModel
            {
                Id = q.Id,
                QuestionText = q.QuestionText,
                QuestionType = q.QuestionType,
                DefaultPoints = q.DefaultPoints,
                OptionsCount = q.Options.Count,
                AlreadyAdded = addedSourceIds.Contains(q.Id)
            })
            .ToListAsync();

        return new ExamDetailsViewModel
        {
            ExamId = exam.Id,
            Title = exam.Title,
            Description = exam.Description,
            SpecializationName = exam.SpecializationName,
            AccessCode = exam.AccessCode,
            AvailabilityStartTime = exam.AvailabilityStartTime,
            AvailabilityEndTime = exam.AvailabilityEndTime,
            DurationMinutes = exam.DurationMinutes,
            TotalScore = exam.TotalScore,
            PassingScore = exam.PassingScore,
            Status = exam.Status,
            AttemptsCount = exam.AttemptsCount,
            BankSearch = bankSearch,
            BankTypeFilter = normalizedFilter,
            Questions = exam.Questions,
            AvailableBankQuestions = availableQuestions
        };
    }

    [HttpGet]
    public async Task<IActionResult> Attempts(
    int? examId = null,
    string statusFilter = "All",
    string resultFilter = "All",
    string? search = null)
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        await CloseExpiredExamsForTeacherAsync(teacher.Id);

        var teacherExams = await _context.Exams
            .AsNoTracking()
            .Where(e => e.TeacherId == teacher.Id)
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new { e.Id, e.Title })
            .ToListAsync();

        var examOptions = new List<SelectListItem>
 {
     new("جميع اختياراتي / كل الاختبارات", "", !examId.HasValue)
 };
        examOptions.AddRange(teacherExams.Select(e => new SelectListItem(
            e.Title,
            e.Id.ToString(),
            examId.HasValue && examId.Value == e.Id)));

        var query = _context.ExamAttempts
            .AsNoTracking()
            .Where(a => a.Exam.TeacherId == teacher.Id)
            .AsQueryable();

        if (examId.HasValue && examId.Value > 0)
        {
            query = query.Where(a => a.ExamId == examId.Value);
        }

        var normalizedStatus = statusFilter switch
        {
            "Submitted" => "Submitted",
            "InProgress" => "InProgress",
            _ => "All"
        };

        query = normalizedStatus switch
        {
            "Submitted" => query.Where(a => a.IsSubmitted),
            "InProgress" => query.Where(a => !a.IsSubmitted),
            _ => query
        };

        var normalizedResult = resultFilter switch
        {
            "Passed" => "Passed",
            "Failed" => "Failed",
            _ => "All"
        };

        query = normalizedResult switch
        {
            "Passed" => query.Where(a => a.IsSubmitted && a.IsPassed),
            "Failed" => query.Where(a => a.IsSubmitted && !a.IsPassed),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(a =>
                a.Student.fullName.Contains(term) ||
                (a.Student.Email != null && a.Student.Email.Contains(term)) ||
                a.Exam.Title.Contains(term));
        }

        var attempts = await query
            .OrderByDescending(a => a.StartedAt)
            .Select(a => new TeacherAttemptItemViewModel
            {
                AttemptId = a.Id,
                ExamId = a.ExamId,
                ExamTitle = a.Exam.Title,
                StudentId = a.StudentId,
                StudentName = a.Student.fullName,
                StudentEmail = a.Student.Email ?? string.Empty,
                StartedAt = a.StartedAt,
                ExpiresAt = a.ExpiresAt,
                SubmittedAt = a.SubmittedAt,
                IsSubmitted = a.IsSubmitted,
                Score = a.Score,
                TotalScore = a.Exam.TotalScore,
                PassingScore = a.Exam.PassingScore,
                IsPassed = a.IsPassed,
                AnsweredQuestionsCount = a.Answers.Count(ans => ans.SelectedOptionId.HasValue),
                TotalQuestionsCount = a.Exam.Questions.Count
            })
            .ToListAsync();

        var submittedList = attempts.Where(a => a.IsSubmitted).ToList();

        var vm = new TeacherAttemptsIndexViewModel
        {
            SpecializationName = teacher.Specialization?.Name ?? "غير محدد",
            SelectedExamId = examId,
            StatusFilter = normalizedStatus,
            ResultFilter = normalizedResult,
            SearchTerm = search,
            TotalAttemptsCount = attempts.Count,
            SubmittedAttemptsCount = submittedList.Count,
            PassedAttemptsCount = submittedList.Count(a => a.IsPassed),
            AverageScore = submittedList.Any() ? Math.Round(submittedList.Average(a => a.Score), 2) : 0m,
            ExamOptions = examOptions,
            Attempts = attempts
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> AttemptDetails(int id)
    {
        var teacher = await GetCurrentTeacherAsync();
        if (teacher is null)
        {
            return Challenge();
        }

        await CloseExpiredExamsForTeacherAsync(teacher.Id);

        var attempt = await _context.ExamAttempts
            .AsNoTracking()
            .Where(a => a.Id == id && a.Exam.TeacherId == teacher.Id)
            .Select(a => new
            {
                a.Id,
                a.ExamId,
                ExamTitle = a.Exam.Title,
                StudentName = a.Student.fullName,
                StudentEmail = a.Student.Email ?? string.Empty,
                a.StartedAt,
                a.ExpiresAt,
                a.SubmittedAt,
                a.IsSubmitted,
                a.Score,
                TotalScore = a.Exam.TotalScore,
                PassingScore = a.Exam.PassingScore,
                a.IsPassed,
                Questions = a.Exam.Questions
                    .OrderBy(q => q.OrderIndex)
                    .ThenBy(q => q.Id)
                    .Select(q => new
                    {
                        q.Id,
                        q.OrderIndex,
                        q.QuestionText,
                        q.QuestionType,
                        q.Points,
                        CorrectOptionText = q.Options
                            .Where(o => o.IsCorrect)
                            .Select(o => o.OptionText)
                            .FirstOrDefault() ?? string.Empty,
                        Answer = a.Answers
                            .Where(ans => ans.ExamQuestionId == q.Id)
                            .Select(ans => new
                            {
                                ans.SelectedOptionId,
                                SelectedOptionText = ans.SelectedOption != null ? ans.SelectedOption.OptionText : null,
                                ans.IsCorrect,
                                ans.EarnedPoints
                            })
                            .FirstOrDefault()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (attempt is null)
        {
            TempData["ErrorMessage"] = "المحاولة المطلوبة غير موجودة.";
            return RedirectToAction(nameof(Attempts));
        }

        var vm = new TeacherAttemptDetailsViewModel
        {
            AttemptId = attempt.Id,
            ExamId = attempt.ExamId,
            ExamTitle = attempt.ExamTitle,
            StudentName = attempt.StudentName,
            StudentEmail = attempt.StudentEmail,
            StartedAt = attempt.StartedAt,
            ExpiresAt = attempt.ExpiresAt,
            SubmittedAt = attempt.SubmittedAt,
            IsSubmitted = attempt.IsSubmitted,
            Score = attempt.Score,
            TotalScore = attempt.TotalScore,
            PassingScore = attempt.PassingScore,
            IsPassed = attempt.IsPassed,
            Answers = attempt.Questions.Select(q => new TeacherAttemptAnswerViewModel
            {
                OrderIndex = q.OrderIndex,
                QuestionText = q.QuestionText,
                QuestionType = q.QuestionType,
                QuestionPoints = q.Points,
                IsAnswered = q.Answer != null && q.Answer.SelectedOptionId.HasValue,
                SelectedOptionText = q.Answer?.SelectedOptionText,
                CorrectOptionText = q.CorrectOptionText,
                IsCorrect = q.Answer?.IsCorrect == true,
                EarnedPoints = q.Answer?.EarnedPoints ?? 0m
            }).ToList()
        };

        return View(vm);
    }
}
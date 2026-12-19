using ExamHub.Data;
using ExamHub.Helpers;
using ExamHub.Models;
using ExamHub.Models.Enums;
using ExamHub.ViewModels.Student;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamHub.Controllers;

[Authorize(Roles = nameof(UserRole.Student))]
public class StudentController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUsers> _userManager;

    public StudentController(
        ApplicationDbContext context,
        UserManager<ApplicationUsers> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(new EnterExamCodeViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnterCode(EnterExamCodeViewModel model)
    {
        var studentId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Challenge();
        }

        var code = (model.AccessCode ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
        {
            ModelState.AddModelError(nameof(model.AccessCode), "يرجى إدخال كود الدخول.");
            return View(nameof(Index), model);
        }

        var exam = await _context.Exams
            .FirstOrDefaultAsync(e => e.AccessCode == code);

        if (exam is null)
        {
            ModelState.AddModelError(nameof(model.AccessCode), "كود الدخول غير صحيح.");
            return View(nameof(Index), model);
        }

        var now = SyriaTimeHelper.Now;
        var startSyria = SyriaTimeHelper.NormalizeSyria(exam.AvailabilityStartTime);
        var endSyria = SyriaTimeHelper.NormalizeSyria(exam.AvailabilityEndTime);

        if (exam.Status == ExamStatus.Published && endSyria <= now)
        {
            exam.Status = ExamStatus.Closed;
            await _context.SaveChangesAsync();
        }

        var existingAttempt = await _context.ExamAttempts
            .FirstOrDefaultAsync(a => a.ExamId == exam.Id && a.StudentId == studentId);

        if (existingAttempt is not null)
        {
            var existingExpires = SyriaTimeHelper.NormalizeSyria(existingAttempt.ExpiresAt);
            if (existingAttempt.IsSubmitted || existingExpires <= now)
            {
                if (!existingAttempt.IsSubmitted)
                {
                    await FinalizeAttemptAsync(existingAttempt, now);
                }
                return RedirectToAction(nameof(Result), new { attemptId = existingAttempt.Id });
            }

            return RedirectToAction(nameof(Lobby), new { examId = exam.Id });
        }

        if (exam.Status != ExamStatus.Published)
        {
            ModelState.AddModelError(nameof(model.AccessCode), "هذا الاختبار غير متاح حالياً (إما لم يُنشر أو مغلق).");
            return View(nameof(Index), model);
        }

        if (now < startSyria)
        {
            ModelState.AddModelError(nameof(model.AccessCode),
                $"لم تبدأ فترة إتاحة الاختبار بعد. تبدأ في: {startSyria:yyyy/MM/dd HH:mm} (توقيت سوريا).");
            return View(nameof(Index), model);
        }

        if (now > endSyria)
        {
            ModelState.AddModelError(nameof(model.AccessCode), "انتهت فترة إتاحة هذا الاختبار ولم يعد كود الدخول صالحاً.");
            return View(nameof(Index), model);
        }

        return RedirectToAction(nameof(Lobby), new { examId = exam.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Lobby(int examId)
    {
        var studentId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Challenge();
        }

        var exam = await _context.Exams
            .AsNoTracking()
            .Include(e => e.Specialization)
            .Include(e => e.Teacher)
            .FirstOrDefaultAsync(e => e.Id == examId);

        if (exam is null)
        {
            TempData["ErrorMessage"] = "الاختبار غير موجود.";
            return RedirectToAction(nameof(Index));
        }

        var attempt = await _context.ExamAttempts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.ExamId == exam.Id && a.StudentId == studentId);

        var questionsCount = await _context.ExamQuestions
            .CountAsync(q => q.ExamId == exam.Id);

        var vm = new ExamLobbyViewModel
        {
            ExamId = exam.Id,
            Title = exam.Title,
            Description = exam.Description,
            SpecializationName = exam.Specialization?.Name ?? "غير محدد",
            TeacherName = exam.Teacher?.fullName ?? "مدرس الاختبار",
            AccessCode = exam.AccessCode,
            AvailabilityStartTime = SyriaTimeHelper.NormalizeSyria(exam.AvailabilityStartTime),
            AvailabilityEndTime = SyriaTimeHelper.NormalizeSyria(exam.AvailabilityEndTime),
            DurationMinutes = exam.DurationMinutes,
            TotalScore = exam.TotalScore,
            PassingScore = exam.PassingScore,
            QuestionsCount = questionsCount,
            ExistingAttemptId = attempt?.Id,
            ExistingAttemptSubmitted = attempt?.IsSubmitted == true
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartExam(int examId)
    {
        var studentId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Challenge();
        }

        var exam = await _context.Exams
            .FirstOrDefaultAsync(e => e.Id == examId);

        if (exam is null)
        {
            TempData["ErrorMessage"] = "الاختبار غير موجود.";
            return RedirectToAction(nameof(Index));
        }

        var now = SyriaTimeHelper.Now;
        var startSyria = SyriaTimeHelper.NormalizeSyria(exam.AvailabilityStartTime);
        var endSyria = SyriaTimeHelper.NormalizeSyria(exam.AvailabilityEndTime);

        if (exam.Status == ExamStatus.Published && endSyria <= now)
        {
            exam.Status = ExamStatus.Closed;
            await _context.SaveChangesAsync();
        }

        var existingAttempt = await _context.ExamAttempts
            .FirstOrDefaultAsync(a => a.ExamId == exam.Id && a.StudentId == studentId);

        if (existingAttempt is not null)
        {
            var existingExpires = SyriaTimeHelper.NormalizeSyria(existingAttempt.ExpiresAt);
            if (!existingAttempt.IsSubmitted && existingExpires <= now)
            {
                await FinalizeAttemptAsync(existingAttempt, now);
                return RedirectToAction(nameof(Result), new { attemptId = existingAttempt.Id });
            }

            if (existingAttempt.IsSubmitted)
            {
                return RedirectToAction(nameof(Result), new { attemptId = existingAttempt.Id });
            }

            return RedirectToAction(nameof(Take), new { attemptId = existingAttempt.Id });
        }

        if (exam.Status != ExamStatus.Published || now < startSyria || now > endSyria)
        {
            TempData["ErrorMessage"] = "الاختبار غير متاح لبدء محاولة جديدة حالياً.";
            return RedirectToAction(nameof(Index));
        }

        var durationMinutes = exam.DurationMinutes > 0 ? exam.DurationMinutes : 30;
        var durationEnd = now.AddMinutes(durationMinutes);
        var expiresAt = durationEnd <= endSyria ? durationEnd : endSyria;

        var attempt = new ExamAttempt
        {
            ExamId = exam.Id,
            StudentId = studentId,
            StartedAt = now,
            ExpiresAt = expiresAt,
            IsSubmitted = false,
            Score = 0m,
            IsPassed = false
        };

        _context.ExamAttempts.Add(attempt);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Take), new { attemptId = attempt.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Take(int attemptId)
    {
        var studentId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Challenge();
        }

        var attempt = await _context.ExamAttempts
            .Include(a => a.Exam)
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.StudentId == studentId);

        if (attempt is null)
        {
            TempData["ErrorMessage"] = "المحاولة غير موجودة.";
            return RedirectToAction(nameof(Index));
        }

        var now = SyriaTimeHelper.Now;
        var expiresSyria = SyriaTimeHelper.NormalizeSyria(attempt.ExpiresAt);

        if (attempt.IsSubmitted || expiresSyria <= now)
        {
            if (!attempt.IsSubmitted)
            {
                await FinalizeAttemptAsync(attempt, now);
            }
            return RedirectToAction(nameof(Result), new { attemptId = attempt.Id });
        }

        var answersMap = await _context.StudentAnswers
            .AsNoTracking()
            .Where(sa => sa.ExamAttemptId == attempt.Id)
            .ToDictionaryAsync(sa => sa.ExamQuestionId, sa => sa.SelectedOptionId);

        var questions = await _context.ExamQuestions
            .AsNoTracking()
            .Where(q => q.ExamId == attempt.ExamId)
            .OrderBy(q => q.OrderIndex)
            .ThenBy(q => q.Id)
            .Select(q => new StudentQuestionItemViewModel
            {
                ExamQuestionId = q.Id,
                OrderIndex = q.OrderIndex,
                QuestionText = q.QuestionText,
                QuestionType = q.QuestionType,
                Points = q.Points,
                SelectedOptionId = answersMap.ContainsKey(q.Id) ? answersMap[q.Id] : null,
                Options = q.Options
                    .OrderBy(o => o.Id)
                    .Select(o => new StudentQuestionOptionViewModel
                    {
                        Id = o.Id,
                        OptionText = o.OptionText
                    })
                    .ToList()
            })
            .ToListAsync();

        var remainingSeconds = Math.Max(0, (int)(expiresSyria - now).TotalSeconds);

        var vm = new TakeExamViewModel
        {
            AttemptId = attempt.Id,
            ExamId = attempt.ExamId,
            ExamTitle = attempt.Exam.Title,
            ExpiresAtUtc = expiresSyria,
            RemainingSeconds = remainingSeconds,
            Questions = questions
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAnswer([FromBody] SaveAnswerRequestModel request)
    {
        var studentId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Unauthorized();
        }

        var attempt = await _context.ExamAttempts
            .FirstOrDefaultAsync(a => a.Id == request.AttemptId && a.StudentId == studentId);

        if (attempt is null)
        {
            return NotFound(new { expired = false, message = "المحاولة غير موجودة." });
        }

        var now = SyriaTimeHelper.Now;
        var expiresSyria = SyriaTimeHelper.NormalizeSyria(attempt.ExpiresAt);

        if (attempt.IsSubmitted || expiresSyria <= now)
        {
            if (!attempt.IsSubmitted)
            {
                await FinalizeAttemptAsync(attempt, now);
            }
            return Ok(new { expired = true, redirectUrl = Url.Action(nameof(Result), new { attemptId = attempt.Id }) });
        }

        var validOption = await _context.ExamQuestionOptions
            .AnyAsync(o => o.Id == request.SelectedOptionId &&
                           o.ExamQuestionId == request.ExamQuestionId &&
                           o.ExamQuestion.ExamId == attempt.ExamId);

        if (!validOption)
        {
            return BadRequest(new { expired = false, message = "خيار غير صالح." });
        }

        var existingAnswer = await _context.StudentAnswers
            .FirstOrDefaultAsync(sa => sa.ExamAttemptId == attempt.Id && sa.ExamQuestionId == request.ExamQuestionId);

        if (existingAnswer is null)
        {
            _context.StudentAnswers.Add(new StudentAnswer
            {
                ExamAttemptId = attempt.Id,
                ExamQuestionId = request.ExamQuestionId,
                SelectedOptionId = request.SelectedOptionId,
                IsCorrect = false,
                EarnedPoints = 0m
            });
        }
        else
        {
            existingAnswer.SelectedOptionId = request.SelectedOptionId;
        }

        await _context.SaveChangesAsync();
        return Ok(new { expired = false, saved = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitExam(int attemptId)
    {
        var studentId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Challenge();
        }

        var attempt = await _context.ExamAttempts
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.StudentId == studentId);

        if (attempt is null)
        {
            TempData["ErrorMessage"] = "المحاولة غير موجودة.";
            return RedirectToAction(nameof(Index));
        }

        await FinalizeAttemptAsync(attempt, SyriaTimeHelper.Now);
        return RedirectToAction(nameof(Result), new { attemptId = attempt.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Result(int attemptId)
    {
        var studentId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Challenge();
        }

        var attempt = await _context.ExamAttempts
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.StudentId == studentId);

        if (attempt is null)
        {
            TempData["ErrorMessage"] = "النتيجة غير موجودة.";
            return RedirectToAction(nameof(History));
        }

        var now = SyriaTimeHelper.Now;
        var expiresSyria = SyriaTimeHelper.NormalizeSyria(attempt.ExpiresAt);

        if (!attempt.IsSubmitted && expiresSyria <= now)
        {
            await FinalizeAttemptAsync(attempt, now);
        }

        var data = await _context.ExamAttempts
            .AsNoTracking()
            .Where(a => a.Id == attempt.Id && a.StudentId == studentId)
            .Select(a => new
            {
                a.Id,
                a.ExamId,
                ExamTitle = a.Exam.Title,
                SpecializationName = a.Exam.Specialization != null ? a.Exam.Specialization.Name : "غير محدد",
                a.StartedAt,
                a.SubmittedAt,
                a.Exam.AvailabilityEndTime,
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

        if (data is null)
        {
            return RedirectToAction(nameof(History));
        }

        var endSyria = SyriaTimeHelper.NormalizeSyria(data.AvailabilityEndTime);
        var windowEnded = now >= endSyria;

        var vm = new StudentResultViewModel
        {
            AttemptId = data.Id,
            ExamId = data.ExamId,
            ExamTitle = data.ExamTitle,
            SpecializationName = data.SpecializationName,
            StartedAt = SyriaTimeHelper.NormalizeSyria(data.StartedAt),
            SubmittedAt = data.SubmittedAt.HasValue ? SyriaTimeHelper.NormalizeSyria(data.SubmittedAt.Value) : null,
            AvailabilityEndTime = endSyria,
            IsAvailabilityWindowEnded = windowEnded,
            Score = data.Score,
            TotalScore = data.TotalScore,
            PassingScore = data.PassingScore,
            IsPassed = data.IsPassed,
            Answers = data.Questions.Select(q => new StudentAnswerReviewViewModel
            {
                OrderIndex = q.OrderIndex,
                QuestionText = q.QuestionText,
                QuestionType = q.QuestionType,
                Points = q.Points,
                IsAnswered = q.Answer != null && q.Answer.SelectedOptionId.HasValue,
                SelectedOptionText = q.Answer?.SelectedOptionText,
                IsCorrect = q.Answer?.IsCorrect == true,
                CorrectOptionText = windowEnded ? q.CorrectOptionText : string.Empty,
                EarnedPoints = q.Answer?.EarnedPoints ?? 0m
            }).ToList()
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> History()
    {
        var studentId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Challenge();
        }

        var now = SyriaTimeHelper.Now;
        var openAttempts = await _context.ExamAttempts
            .Where(a => a.StudentId == studentId && !a.IsSubmitted)
            .ToListAsync();

        foreach (var att in openAttempts)
        {
            if (SyriaTimeHelper.NormalizeSyria(att.ExpiresAt) <= now)
            {
                await FinalizeAttemptAsync(att, now);
            }
        }

        var list = await _context.ExamAttempts
            .AsNoTracking()
            .Where(a => a.StudentId == studentId)
            .OrderByDescending(a => a.StartedAt)
            .Select(a => new StudentAttemptHistoryItemViewModel
            {
                AttemptId = a.Id,
                ExamId = a.ExamId,
                ExamTitle = a.Exam.Title,
                SpecializationName = a.Exam.Specialization != null ? a.Exam.Specialization.Name : "غير محدد",
                StartedAt = a.StartedAt,
                SubmittedAt = a.SubmittedAt,
                AvailabilityEndTime = a.Exam.AvailabilityEndTime,
                IsSubmitted = a.IsSubmitted,
                IsAvailabilityWindowEnded = now >= a.Exam.AvailabilityEndTime,
                Score = a.Score,
                TotalScore = a.Exam.TotalScore,
                PassingScore = a.Exam.PassingScore,
                IsPassed = a.IsPassed
            })
            .ToListAsync();

        return View(list);
    }

    private async Task FinalizeAttemptAsync(ExamAttempt attempt, DateTime nowSyria)
    {
        if (attempt.IsSubmitted)
        {
            return;
        }

        var exam = await _context.Exams
            .Include(e => e.Questions)
                .ThenInclude(q => q.Options)
            .FirstOrDefaultAsync(e => e.Id == attempt.ExamId);

        if (exam is null)
        {
            return;
        }

        var answers = await _context.StudentAnswers
            .Where(sa => sa.ExamAttemptId == attempt.Id)
            .ToListAsync();

        var answerByQuestionId = answers.ToDictionary(a => a.ExamQuestionId);
        decimal totalEarned = 0m;

        foreach (var q in exam.Questions)
        {
            var correctOption = q.Options.FirstOrDefault(o => o.IsCorrect);
            answerByQuestionId.TryGetValue(q.Id, out var studentAnswer);

            var selectedId = studentAnswer?.SelectedOptionId;
            var isCorrect = selectedId.HasValue && correctOption != null && selectedId.Value == correctOption.Id;
            var earned = isCorrect ? q.Points : 0m;
            totalEarned += earned;

            if (studentAnswer is null)
            {
                _context.StudentAnswers.Add(new StudentAnswer
                {
                    ExamAttemptId = attempt.Id,
                    ExamQuestionId = q.Id,
                    SelectedOptionId = null,
                    IsCorrect = false,
                    EarnedPoints = 0m
                });
            }
            else
            {
                studentAnswer.IsCorrect = isCorrect;
                studentAnswer.EarnedPoints = earned;
            }
        }

        var expiresSyria = SyriaTimeHelper.NormalizeSyria(attempt.ExpiresAt);
        var endSyria = SyriaTimeHelper.NormalizeSyria(exam.AvailabilityEndTime);

        attempt.SubmittedAt = nowSyria <= expiresSyria ? nowSyria : expiresSyria;
        attempt.IsSubmitted = true;
        attempt.Score = totalEarned;
        attempt.IsPassed = totalEarned >= exam.PassingScore;

        if (exam.Status == ExamStatus.Published && endSyria <= nowSyria)
        {
            exam.Status = ExamStatus.Closed;
        }

        await _context.SaveChangesAsync();
    }
}
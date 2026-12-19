using Microsoft.AspNetCore.Mvc.Rendering;

namespace ExamHub.ViewModels.Teacher;

public class TeacherAttemptsIndexViewModel
{
    public string SpecializationName { get; set; } = string.Empty;
    public int? SelectedExamId { get; set; }
    public string StatusFilter { get; set; } = "All";   // All | Submitted | InProgress
    public string ResultFilter { get; set; } = "All";   // All | Passed | Failed
    public string? SearchTerm { get; set; }

    public int TotalAttemptsCount { get; set; }
    public int SubmittedAttemptsCount { get; set; }
    public int PassedAttemptsCount { get; set; }
    public decimal AverageScore { get; set; }

    public List<SelectListItem> ExamOptions { get; set; } = new();
    public List<TeacherAttemptItemViewModel> Attempts { get; set; } = new();
}
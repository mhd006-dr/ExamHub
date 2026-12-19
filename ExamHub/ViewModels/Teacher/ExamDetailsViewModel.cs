using System.ComponentModel.DataAnnotations;
using ExamHub.Models.Enums;

namespace ExamHub.ViewModels.Teacher;

public class ExamDetailsViewModel
{
    public int ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string SpecializationName { get; set; } = string.Empty;
    public string AccessCode { get; set; } = string.Empty;
    public DateTime AvailabilityStartTime { get; set; }
    public DateTime AvailabilityEndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal TotalScore { get; set; }
    public ExamStatus Status { get; set; }
    public int AttemptsCount { get; set; }

    public bool IsDraft => Status == ExamStatus.Draft;
    public bool CanPublish => IsDraft && Questions.Count > 0 && TotalScore > 0 && PassingScore >= 0 && PassingScore <= TotalScore;

    [Range(0, 100000, ErrorMessage = "درجة النجاح يجب أن تكون 0 أو أكثر")]
    [Display(Name = "درجة النجاح")]
    public decimal PassingScore { get; set; }

    public string? BankSearch { get; set; }
    public string BankTypeFilter { get; set; } = "All";

    public List<ExamQuestionSnapshotViewModel> Questions { get; set; } = new();
    public List<AvailableBankQuestionViewModel> AvailableBankQuestions { get; set; } = new();
}
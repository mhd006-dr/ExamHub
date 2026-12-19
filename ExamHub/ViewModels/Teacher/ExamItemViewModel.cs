using ExamHub.Models.Enums;

namespace ExamHub.ViewModels.Teacher;

public class ExamItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string AccessCode { get; set; } = string.Empty;
    public DateTime AvailabilityStartTime { get; set; }
    public DateTime AvailabilityEndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal TotalScore { get; set; }
    public decimal PassingScore { get; set; }
    public ExamStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public int QuestionsCount { get; set; }
    public int AttemptsCount { get; set; }

    public bool IsExpiredByTime => AvailabilityEndTime <= DateTime.UtcNow;
    public bool IsCodeActive => Status == ExamStatus.Published && !IsExpiredByTime;
    public bool CanEditCoreSettings => Status == ExamStatus.Draft;
    public bool CanPublish => Status == ExamStatus.Draft && QuestionsCount > 0 && PassingScore <= TotalScore;
    public bool CanClose => Status == ExamStatus.Published;
}
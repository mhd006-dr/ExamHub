namespace ExamHub.ViewModels.Student;

public class ExamLobbyViewModel
{
    public int ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string SpecializationName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string AccessCode { get; set; } = string.Empty;
    public DateTime AvailabilityStartTime { get; set; }
    public DateTime AvailabilityEndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal TotalScore { get; set; }
    public decimal PassingScore { get; set; }
    public int QuestionsCount { get; set; }
    public int? ExistingAttemptId { get; set; }
    public bool ExistingAttemptSubmitted { get; set; }
}
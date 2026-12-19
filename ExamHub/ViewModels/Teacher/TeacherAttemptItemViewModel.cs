namespace ExamHub.ViewModels.Teacher;

public class TeacherAttemptItemViewModel
{
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string StudentEmail { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public bool IsSubmitted { get; set; }
    public decimal Score { get; set; }
    public decimal TotalScore { get; set; }
    public decimal PassingScore { get; set; }
    public bool IsPassed { get; set; }
    public int AnsweredQuestionsCount { get; set; }
    public int TotalQuestionsCount { get; set; }
}
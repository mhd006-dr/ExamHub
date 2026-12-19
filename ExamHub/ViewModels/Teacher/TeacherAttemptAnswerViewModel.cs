using ExamHub.Models.Enums;

namespace ExamHub.ViewModels.Teacher;

public class TeacherAttemptAnswerViewModel
{
    public int OrderIndex { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; }
    public decimal QuestionPoints { get; set; }
    public string? SelectedOptionText { get; set; }
    public string CorrectOptionText { get; set; } = string.Empty;
    public bool IsAnswered { get; set; }
    public bool IsCorrect { get; set; }
    public decimal EarnedPoints { get; set; }
}

public class TeacherAttemptDetailsViewModel
{
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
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
    public List<TeacherAttemptAnswerViewModel> Answers { get; set; } = new();
}
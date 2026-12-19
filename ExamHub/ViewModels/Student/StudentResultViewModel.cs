using ExamHub.Models.Enums;

namespace ExamHub.ViewModels.Student;

public class StudentAnswerReviewViewModel
{
    public int OrderIndex { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; }
    public decimal Points { get; set; }
    public bool IsAnswered { get; set; }
    public string? SelectedOptionText { get; set; }
    public bool IsCorrect { get; set; }
    public string CorrectOptionText { get; set; } = string.Empty;
    public decimal EarnedPoints { get; set; }
}

public class StudentResultViewModel
{
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public string SpecializationName { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime AvailabilityEndTime { get; set; }
    public bool IsAvailabilityWindowEnded { get; set; }
    public decimal Score { get; set; }
    public decimal TotalScore { get; set; }
    public decimal PassingScore { get; set; }
    public bool IsPassed { get; set; }
    public List<StudentAnswerReviewViewModel> Answers { get; set; } = new();
}

public class StudentAttemptHistoryItemViewModel
{
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public string SpecializationName { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime AvailabilityEndTime { get; set; }
    public bool IsSubmitted { get; set; }
    public bool IsAvailabilityWindowEnded { get; set; }
    public decimal Score { get; set; }
    public decimal TotalScore { get; set; }
    public decimal PassingScore { get; set; }
    public bool IsPassed { get; set; }
}
namespace ExamHub.Models;

public class StudentAnswer
{
    public int Id { get; set; }
    public int ExamAttemptId { get; set; }
    public ExamAttempt ExamAttempt { get; set; } = null!;

    public int ExamQuestionId { get; set; }
    public ExamQuestion ExamQuestion { get; set; } = null!;

    // nullable لأن الطالب قد يترك السؤال دون إجابة أو ينتهي الوقت قبل اختياره
    public int? SelectedOptionId { get; set; }
    public ExamQuestionOption? SelectedOption { get; set; }

    public bool IsCorrect { get; set; }
    public decimal EarnedPoints { get; set; }
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
}
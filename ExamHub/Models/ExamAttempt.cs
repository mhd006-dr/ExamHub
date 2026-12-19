namespace ExamHub.Models;

public class ExamAttempt
{
    public int Id { get; set; }
    public int ExamId { get; set; }
    public Exam Exam { get; set; } = null!;

    public string StudentId { get; set; } = string.Empty;
    public ApplicationUsers Student { get; set; } = null!;

    public DateTime StartedAt { get; set; }
    // يمثل MIN(StartedAt + DurationMinutes, AvailabilityEndTime) عند إنشاء المحاولة
    public DateTime ExpiresAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public bool IsSubmitted { get; set; }

    public decimal Score { get; set; }
    public bool IsPassed { get; set; }

    public ICollection<StudentAnswer> Answers { get; set; } = new List<StudentAnswer>();
}
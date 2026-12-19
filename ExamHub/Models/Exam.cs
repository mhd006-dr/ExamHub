    using ExamHub.Models.Enums;

namespace ExamHub.Models;

public class Exam
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string AccessCode { get; set; } = string.Empty;

    // توقيت إتاحة الاختبار ومدة المحاولة بالدقائق (UTC)
    public DateTime AvailabilityStartTime { get; set; }
    public DateTime AvailabilityEndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal TotalScore { get; set; }
    public decimal PassingScore { get; set; }
    public ExamStatus Status { get; set; } = ExamStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string TeacherId { get; set; } = string.Empty;
    public ApplicationUsers Teacher { get; set; } = null!;

    public int SpecializationId { get; set; }
    public Specialization Specialization { get; set; } = null!;

    public ICollection<ExamQuestion> Questions { get; set; } = new List<ExamQuestion>();
    public ICollection<ExamAttempt> Attempts { get; set; } = new List<ExamAttempt>();
}
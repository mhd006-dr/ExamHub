namespace ExamHub.Models;

public class TeacherInviteCode
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public bool IsUsed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }

    public string CreatedByAdminId { get; set; } = string.Empty;
    public ApplicationUsers CreatedByAdmin { get; set; } = null!;

    public string? UsedByTeacherId { get; set; }
    public ApplicationUsers? UsedByTeacher { get; set; }
}
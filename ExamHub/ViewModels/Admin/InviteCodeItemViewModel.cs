namespace ExamHub.ViewModels.Admin;

public class InviteCodeItemViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public bool IsUsed { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public string CreatedByAdminName { get; set; } = string.Empty;
    public string? UsedByTeacherName { get; set; }
    public string? UsedByTeacherEmail { get; set; }

    public bool IsExpired => !IsUsed && ExpiresAt.HasValue && ExpiresAt.Value <= DateTime.UtcNow;
    public bool IsAvailable => !IsUsed && !IsExpired;
    public bool CanDelete => !IsUsed;
}
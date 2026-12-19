using ExamHub.Models.Enums;

namespace ExamHub.ViewModels.Admin;

public class AdminUserItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole RoleType { get; set; }
    public string? SpecializationName { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    public bool CanToggleStatus => RoleType != UserRole.Admin;
}
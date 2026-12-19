namespace ExamHub.ViewModels.Admin;

public class AdminUserIndexViewModel
{
    // البحث والتصفية
    public string? SearchTerm { get; set; }
    public string RoleFilter { get; set; } = "All";     // All | Teacher | Student
    public string StatusFilter { get; set; } = "All";   // All | Active | Inactive

    // إحصائيات سريعة
    public int TotalUsersCount { get; set; }
    public int TeachersCount { get; set; }
    public int StudentsCount { get; set; }
    public int InactiveUsersCount { get; set; }

    public List<AdminUserItemViewModel> Users { get; set; } = new();
}
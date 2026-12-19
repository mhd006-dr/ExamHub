namespace ExamHub.ViewModels.Teacher;

public class TeacherDashboardViewModel
{
    public string SpecializationName { get; set; } = string.Empty;
    public int TotalQuestions { get; set; }
    public int ActiveQuestions { get; set; }
    public int DraftExams { get; set; }
    public int PublishedExams { get; set; }
    public int ClosedExams { get; set; }
    public int TotalAttempts { get; set; }
}
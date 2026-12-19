namespace ExamHub.ViewModels.Admin;

public class SpecializationItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int TeachersCount { get; set; }
    public int QuestionsCount { get; set; }
    public int ExamsCount { get; set; }

    public bool CanDelete => TeachersCount == 0 && QuestionsCount == 0 && ExamsCount == 0;
}
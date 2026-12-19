namespace ExamHub.ViewModels.Teacher;

public class ExamIndexViewModel
{
    public string SpecializationName { get; set; } = string.Empty;
    public string? SearchTerm { get; set; }
    public string StatusFilter { get; set; } = "All"; // All | Draft | Published | Closed

    public List<ExamItemViewModel> Items { get; set; } = new();
    public ExamFormViewModel FormModel { get; set; } = new();
}
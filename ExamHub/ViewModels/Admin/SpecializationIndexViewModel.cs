namespace ExamHub.ViewModels.Admin;

public class SpecializationIndexViewModel
{
    public string? SearchTerm { get; set; }
    public string StatusFilter { get; set; } = "All"; // All | Active | Inactive
    public List<SpecializationItemViewModel> Items { get; set; } = new();
    public SpecializationFormViewModel FormModel { get; set; } = new();
}
namespace ExamHub.ViewModels.Teacher;

public class QuestionBankIndexViewModel
{
    public string SpecializationName { get; set; } = string.Empty;
    public string? SearchTerm { get; set; }
    public string TypeFilter { get; set; } = "All";   
    public List<QuestionBankItemViewModel> Items { get; set; } = new();
    public QuestionBankFormViewModel FormModel { get; set; } = new();
}
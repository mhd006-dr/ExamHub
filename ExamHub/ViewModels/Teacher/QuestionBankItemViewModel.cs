using ExamHub.Models.Enums;

namespace ExamHub.ViewModels.Teacher;

public class QuestionBankItemViewModel
{
    public int Id { get; set; }
    public QuestionType QuestionType { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public decimal DefaultPoints { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int OptionsCount { get; set; }
    public int UsedInExamsCount { get; set; }
    public List<QuestionOptionFormViewModel> Options { get; set; } = new();
    public bool CanDelete => UsedInExamsCount == 0;
}
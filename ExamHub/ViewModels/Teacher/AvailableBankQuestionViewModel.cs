using ExamHub.Models.Enums;

namespace ExamHub.ViewModels.Teacher;

public class AvailableBankQuestionViewModel
{
    public int Id { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; }
    public decimal DefaultPoints { get; set; }
    public int OptionsCount { get; set; }
    public bool AlreadyAdded { get; set; }
}
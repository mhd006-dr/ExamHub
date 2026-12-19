using ExamHub.Models.Enums;

namespace ExamHub.ViewModels.Teacher;

public class ExamQuestionOptionSnapshotViewModel
{
    public int Id { get; set; }
    public string OptionText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}

public class ExamQuestionSnapshotViewModel
{
    public int Id { get; set; }
    public int? SourceBankQuestionId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; }
    public decimal Points { get; set; }
    public int OrderIndex { get; set; }
    public List<ExamQuestionOptionSnapshotViewModel> Options { get; set; } = new();
}
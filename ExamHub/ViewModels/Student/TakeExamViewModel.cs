using ExamHub.Models.Enums;

namespace ExamHub.ViewModels.Student;

public class StudentQuestionOptionViewModel
{
    public int Id { get; set; }
    public string OptionText { get; set; } = string.Empty;
}

public class StudentQuestionItemViewModel
{
    public int ExamQuestionId { get; set; }
    public int OrderIndex { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; }
    public decimal Points { get; set; }
    public int? SelectedOptionId { get; set; }
    public List<StudentQuestionOptionViewModel> Options { get; set; } = new();
}

public class TakeExamViewModel
{
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public int RemainingSeconds { get; set; }
    public List<StudentQuestionItemViewModel> Questions { get; set; } = new();
}

public class SaveAnswerRequestModel
{
    public int AttemptId { get; set; }
    public int ExamQuestionId { get; set; }
    public int SelectedOptionId { get; set; }
}
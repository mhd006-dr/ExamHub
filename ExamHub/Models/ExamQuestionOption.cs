namespace ExamHub.Models;

public class ExamQuestionOption
{
    public int Id { get; set; }
    public int ExamQuestionId { get; set; }
    public ExamQuestion ExamQuestion { get; set; } = null!;

    // لقطة الخيار (بما في ذلك خياري "True" و"False" لأسئلة الصح والخطأ)
    public string OptionText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }

    public ICollection<StudentAnswer> SelectedByAnswers { get; set; } = new List<StudentAnswer>();
}
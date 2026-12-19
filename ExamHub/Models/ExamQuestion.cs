using ExamHub.Models.Enums;

namespace ExamHub.Models;

public class ExamQuestion
{
    public int Id { get; set; }
    public int ExamId { get; set; }
    public Exam Exam { get; set; } = null!;

    // مرجع اختياري للسؤال الأصلي في البنك (قد يكون null إذا أُضيف مباشرة)
    public int? SourceBankQuestionId { get; set; }
    public QuestionBankItem? SourceBankQuestion { get; set; }

    // لقطة السؤال (Question Snapshot) لحماية الاختبار من أي تعديل لاحق في البنك
    public string QuestionText { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; }
    public decimal Points { get; set; }
    public int OrderIndex { get; set; }

    public ICollection<ExamQuestionOption> Options { get; set; } = new List<ExamQuestionOption>();
    public ICollection<StudentAnswer> StudentAnswers { get; set; } = new List<StudentAnswer>();
}
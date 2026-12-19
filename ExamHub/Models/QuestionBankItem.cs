using ExamHub.Models.Enums;

namespace ExamHub.Models;

public class QuestionBankItem
{
    public int Id { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public decimal DefaultPoints { get; set; } = 1;

    public string TeacherId { get; set; } = string.Empty;
    public ApplicationUsers Teacher { get; set; } = null!;

    public int SpecializationId { get; set; }
    public Specialization Specialization { get; set; } = null!;

    public ICollection<QuestionBankOption> Options { get; set; } = new List<QuestionBankOption>();
    public ICollection<ExamQuestion> ExamQuestions { get; set; } = new List<ExamQuestion>();
}
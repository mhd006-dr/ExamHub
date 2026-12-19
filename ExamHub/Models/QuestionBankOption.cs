namespace ExamHub.Models;

public class QuestionBankOption
{
    public int Id { get; set; }
    public int QuestionBankItemId { get; set; }
    public QuestionBankItem QuestionBankItem { get; set; } = null!;

    public string OptionText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}
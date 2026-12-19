using System.ComponentModel.DataAnnotations;

namespace ExamHub.ViewModels.Teacher;

public class QuestionOptionFormViewModel
{
    public int? Id { get; set; }

    [StringLength(1000, ErrorMessage = "نص الخيار يجب ألا يتجاوز 1000 حرف")]
    public string OptionText { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }
}
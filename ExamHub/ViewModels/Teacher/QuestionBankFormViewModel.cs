using System.ComponentModel.DataAnnotations;
using ExamHub.Models.Enums;

namespace ExamHub.ViewModels.Teacher;

public class QuestionBankFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "نوع السؤال مطلوب")]
    [Display(Name = "نوع السؤال")]
    public QuestionType QuestionType { get; set; } = QuestionType.MultipleChoice;

    [Required(ErrorMessage = "نص السؤال مطلوب")]
    [StringLength(2000, MinimumLength = 5, ErrorMessage = "نص السؤال يجب أن يكون بين 5 و2000 حرف")]
    [Display(Name = "نص السؤال")]
    public string QuestionText { get; set; } = string.Empty;

    [Range(0.5, 100, ErrorMessage = "النقاط يجب أن تكون بين 0.5 و100")]
    [Display(Name = "النقاط الافتراضية")]
    public decimal DefaultPoints { get; set; } = 1;
    public List<QuestionOptionFormViewModel> Options { get; set; } = new()
    {
        new QuestionOptionFormViewModel(),
        new QuestionOptionFormViewModel(),
        new QuestionOptionFormViewModel(),
        new QuestionOptionFormViewModel()
    };
}
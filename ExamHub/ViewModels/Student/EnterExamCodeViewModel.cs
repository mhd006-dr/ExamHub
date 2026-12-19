using System.ComponentModel.DataAnnotations;

namespace ExamHub.ViewModels.Student;

public class EnterExamCodeViewModel
{
    [Required(ErrorMessage = "كود الدخول مطلوب")]
    [StringLength(20, MinimumLength = 4, ErrorMessage = "كود الدخول غير صالح")]
    [Display(Name = "كود الدخول للاختبار")]
    public string AccessCode { get; set; } = string.Empty;
}
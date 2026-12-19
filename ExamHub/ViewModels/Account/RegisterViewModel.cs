using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ExamHub.ViewModels.Account;

public class RegisterViewModel
{
    // يحدد التبويب المختار: "Student" أو "Teacher"
    [Required]
    public string ActiveTab { get; set; } = "Student";

    // الحقول المشتركة بين الطالب والمعلم
    [Required(ErrorMessage = "الاسم الكامل مطلوب")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "الاسم يجب أن يكون بين 3 و150 حرفاً")]
    [Display(Name = "الاسم الكامل")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة")]
    [Display(Name = "البريد الإلكتروني")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "كلمة المرور يجب ألا تقل عن 6 أحرف")]
    [DataType(DataType.Password)]
    [Display(Name = "كلمة المرور")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "كلمتا المرور غير متطابقتين")]
    [Display(Name = "تأكيد كلمة المرور")]
    public string ConfirmPassword { get; set; } = string.Empty;

    // الحقول الخاصة بالمعلم فقط
    [Display(Name = "كود الدعوة")]
    [StringLength(50, ErrorMessage = "كود الدعوة غير صالح")]
    public string? InviteCode { get; set; }

    [Display(Name = "التخصص")]
    public int? SpecializationId { get; set; }

    // قائمة التخصصات الفعالة لعرضها في تبويب المعلم
    public IEnumerable<SelectListItem> Specializations { get; set; } = Enumerable.Empty<SelectListItem>();
}
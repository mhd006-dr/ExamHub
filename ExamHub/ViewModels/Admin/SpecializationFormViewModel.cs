using System.ComponentModel.DataAnnotations;

namespace ExamHub.ViewModels.Admin;

public class SpecializationFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "اسم التخصص مطلوب")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "اسم التخصص يجب أن يكون بين 2 و120 حرفاً")]
    [Display(Name = "اسم التخصص")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "الوصف يجب ألا يتجاوز 500 حرف")]
    [Display(Name = "الوصف")]
    public string? Description { get; set; }

    [Display(Name = "فعّال")]
    public bool IsActive { get; set; } = true;
}   
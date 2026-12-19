using System.ComponentModel.DataAnnotations;

namespace ExamHub.ViewModels.Teacher;

public class ExamFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "عنوان الاختبار مطلوب")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "عنوان الاختبار يجب أن يكون بين 3 و200 حرف")]
    [Display(Name = "عنوان الاختبار")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "الوصف يجب ألا يتجاوز 1000 حرف")]
    [Display(Name = "الوصف والتعليمات")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "كود الدخول مطلوب")]
    [StringLength(20, MinimumLength = 4, ErrorMessage = "كود الدخول يجب أن يكون بين 4 و20 حرفاً")]
    [Display(Name = "كود الدخول")]
    public string AccessCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "بداية فترة الإتاحة مطلوبة")]
    [Display(Name = "بداية فترة الإتاحة (UTC)")]
    public DateTime AvailabilityStartTime { get; set; }

    [Required(ErrorMessage = "نهاية فترة الإتاحة مطلوبة")]
    [Display(Name = "نهاية فترة الإتاحة (UTC)")]
    public DateTime AvailabilityEndTime { get; set; }

    [Range(1, 600, ErrorMessage = "مدة الاختبار يجب أن تكون بين 1 و600 دقيقة")]
    [Display(Name = "مدة المحاولة (بالدقائق)")]
    public int DurationMinutes { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "درجة النجاح يجب أن تكون 0 أو أكثر")]
    [Display(Name = "درجة النجاح")]
    public decimal PassingScore { get; set; }
}
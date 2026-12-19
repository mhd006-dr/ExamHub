using System.ComponentModel.DataAnnotations;

namespace ExamHub.ViewModels.Admin;

public class InviteCodeIndexViewModel
{
    // خيارات الصلاحية عند التوليد: "None" | "7" | "14" | "30" | "Custom"
    [Display(Name = "مدة الصلاحية")]
    public string ExpiryOption { get; set; } = "None";

    [DataType(DataType.Date)]
    [Display(Name = "تاريخ الانتهاء")]
    public DateTime? CustomExpiresAt { get; set; }

    public string? NewlyGeneratedCode { get; set; }

    // البحث والتصفية: All | Available | Used | Expired
    public string? SearchTerm { get; set; }
    public string StatusFilter { get; set; } = "All";

    public int AvailableCount { get; set; }
    public int UsedCount { get; set; }
    public int ExpiredCount { get; set; }

    public List<InviteCodeItemViewModel> Items { get; set; } = new();
}
using ExamHub.Models.Enums;
using Microsoft.AspNetCore.Identity;

namespace ExamHub.Models
{
    public class ApplicationUsers: IdentityUser
    {
        public string fullName { get; set; } = string.Empty;
        public UserRole userRole { get; set; }
        public bool isActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // مطلوب للمدرس فقط ويكون null للطالب والمدير
        public int? SpecializationId { get; set; }
        public Specialization? Specialization { get; set; }

        // علاقات المدرس
        public ICollection<QuestionBankItem> QuestionBankItems { get; set; } = new List<QuestionBankItem>();
        public ICollection<Exam> CreatedExams { get; set; } = new List<Exam>();
        public ICollection<TeacherInviteCode> CreatedInviteCodes { get; set; } = new List<TeacherInviteCode>();
        public ICollection<TeacherInviteCode> UsedInviteCodes { get; set; } = new List<TeacherInviteCode>();

        // علاقات الطالب
        public ICollection<ExamAttempt> ExamAttempts { get; set; } = new List<ExamAttempt>();
    }
}

using ExamHub.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ExamHub.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUsers>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Specialization> Specializations => Set<Specialization>();
    public DbSet<TeacherInviteCode> TeacherInviteCodes => Set<TeacherInviteCode>();
    public DbSet<QuestionBankItem> QuestionBankItems => Set<QuestionBankItem>();
    public DbSet<QuestionBankOption> QuestionBankOptions => Set<QuestionBankOption>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<ExamQuestion> ExamQuestions => Set<ExamQuestion>();
    public DbSet<ExamQuestionOption> ExamQuestionOptions => Set<ExamQuestionOption>();
    public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>();
    public DbSet<StudentAnswer> StudentAnswers => Set<StudentAnswer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. إعدادات ApplicationUser والتخصص
        modelBuilder.Entity<ApplicationUsers>(entity =>
        {
            entity.Property(u => u.fullName)
                  .HasMaxLength(150)
                  .IsRequired();

            entity.HasOne(u => u.Specialization)
                  .WithMany(s => s.Teachers)
                  .HasForeignKey(u => u.SpecializationId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 2. إعدادات Specialization
        modelBuilder.Entity<Specialization>(entity =>
        {
            entity.Property(s => s.Name)
                  .HasMaxLength(120)
                  .IsRequired();

            entity.HasIndex(s => s.Name)
                  .IsUnique();
        });

        // 3. إعدادات TeacherInviteCode
        modelBuilder.Entity<TeacherInviteCode>(entity =>
        {
            entity.Property(c => c.Code)
                  .HasMaxLength(50)
                  .IsRequired();

            entity.HasIndex(c => c.Code)
                  .IsUnique();

            entity.HasOne(c => c.CreatedByAdmin)
                  .WithMany(u => u.CreatedInviteCodes)
                  .HasForeignKey(c => c.CreatedByAdminId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.UsedByTeacher)
                  .WithMany(u => u.UsedInviteCodes)
                  .HasForeignKey(c => c.UsedByTeacherId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 4. إعدادات QuestionBankItem و QuestionBankOption
        modelBuilder.Entity<QuestionBankItem>(entity =>
        {
            entity.Property(q => q.QuestionText)
                  .HasMaxLength(2000)
                  .IsRequired();

            entity.HasOne(q => q.Teacher)
                  .WithMany(u => u.QuestionBankItems)
                  .HasForeignKey(q => q.TeacherId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(q => q.Specialization)
                  .WithMany(s => s.QuestionBankItems)
                  .HasForeignKey(q => q.SpecializationId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QuestionBankOption>(entity =>
        {
            entity.Property(o => o.OptionText)
                  .HasMaxLength(1000)
                  .IsRequired();

            entity.HasOne(o => o.QuestionBankItem)
                  .WithMany(q => q.Options)
                  .HasForeignKey(o => o.QuestionBankItemId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // 5. إعدادات Exam
        modelBuilder.Entity<Exam>(entity =>
        {
            entity.Property(e => e.TotalScore)
                  .HasPrecision(6, 2)
                  .HasDefaultValue(0m);

            entity.Property(e => e.PassingScore)
                  .HasPrecision(6, 2)
                  .HasDefaultValue(0m);

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_Exam_PassingScore_Min",
                "[PassingScore] >= 0"));

            entity.Property(e => e.Title)
                  .HasMaxLength(200)
                  .IsRequired();

            entity.Property(e => e.AccessCode)
                  .HasMaxLength(50)
                  .IsRequired();

            entity.HasIndex(e => e.AccessCode)
                  .IsUnique();

            entity.Property(e => e.PassingScore)
                  .HasPrecision(6, 2);

            entity.HasOne(e => e.Teacher)
                  .WithMany(u => u.CreatedExams)
                  .HasForeignKey(e => e.TeacherId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Specialization)
                  .WithMany(s => s.Exams)
                  .HasForeignKey(e => e.SpecializationId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 6. إعدادات ExamQuestion و ExamQuestionOption (لقطة السؤال والخيارات)
        modelBuilder.Entity<ExamQuestion>(entity =>
        {
            entity.Property(eq => eq.QuestionText)
                  .HasMaxLength(2000)
                  .IsRequired();

            entity.Property(eq => eq.Points)
                  .HasPrecision(6, 2);

            entity.HasOne(eq => eq.Exam)
                  .WithMany(e => e.Questions)
                  .HasForeignKey(eq => eq.ExamId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(eq => eq.SourceBankQuestion)
                  .WithMany(q => q.ExamQuestions)
                  .HasForeignKey(eq => eq.SourceBankQuestionId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ExamQuestionOption>(entity =>
        {
            entity.Property(eo => eo.OptionText)
                  .HasMaxLength(1000)
                  .IsRequired();

            entity.HasOne(eo => eo.ExamQuestion)
                  .WithMany(eq => eq.Options)
                  .HasForeignKey(eo => eo.ExamQuestionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // 7. إعدادات ExamAttempt (محاولة واحدة لكل طالب في الاختبار)
        modelBuilder.Entity<ExamAttempt>(entity =>
        {
            entity.Property(a => a.Score)
                  .HasPrecision(6, 2);

            entity.HasIndex(a => new { a.ExamId, a.StudentId })
                  .IsUnique();

            entity.HasOne(a => a.Exam)
                  .WithMany(e => e.Attempts)
                  .HasForeignKey(a => a.ExamId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Student)
                  .WithMany(u => u.ExamAttempts)
                  .HasForeignKey(a => a.StudentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 8. إعدادات StudentAnswer (إجابة واحدة لكل سؤال في المحاولة)
        modelBuilder.Entity<StudentAnswer>(entity =>
        {
            entity.Property(sa => sa.EarnedPoints)
                  .HasPrecision(6, 2);

            entity.HasIndex(sa => new { sa.ExamAttemptId, sa.ExamQuestionId })
                  .IsUnique();

            entity.HasOne(sa => sa.ExamAttempt)
                  .WithMany(a => a.Answers)
                  .HasForeignKey(sa => sa.ExamAttemptId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(sa => sa.ExamQuestion)
                  .WithMany(eq => eq.StudentAnswers)
                  .HasForeignKey(sa => sa.ExamQuestionId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(sa => sa.SelectedOption)
                  .WithMany(eo => eo.SelectedByAnswers)
                  .HasForeignKey(sa => sa.SelectedOptionId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<QuestionBankItem>(entity =>
        {
            entity.Property(q => q.DefaultPoints)
                  .HasPrecision(5, 2);
        });
    }
}
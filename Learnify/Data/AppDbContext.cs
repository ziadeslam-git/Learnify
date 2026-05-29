using Learnify.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Learnify.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Module> Modules { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<QuestionOption> QuestionOptions { get; set; }
        public DbSet<UserModuleSession> UserModuleSessions { get; set; }
        public DbSet<UserAnswer> UserAnswers { get; set; }
        public DbSet<UserOverallResult> UserOverallResults { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ─── ApplicationUser: unique index on GoogleId ───────────────────────────
            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.GoogleId)
                .IsUnique()
                .HasFilter("[GoogleId] IS NOT NULL"); // allow multiple NULLs

            // ─── UserModuleSession: composite index (UserId, ModuleId) ───────────────
            builder.Entity<UserModuleSession>()
                .HasIndex(s => new { s.UserId, s.ModuleId })
                .HasDatabaseName("IX_UserModuleSession_UserId_ModuleId");

            // UserModuleSession.Percentage precision
            builder.Entity<UserModuleSession>()
                .Property(s => s.Percentage)
                .HasPrecision(5, 2);

            // ─── UserAnswer: index on SessionId ─────────────────────────────────────
            builder.Entity<UserAnswer>()
                .HasIndex(a => a.SessionId)
                .HasDatabaseName("IX_UserAnswer_SessionId");

            // ─── UserAnswer FK cascade rules ─────────────────────────────────────────
            // SQL Server does not allow multiple cascade paths to the same table.
            // SessionId  → Cascade  : deleting a session removes all its answers
            // QuestionId → Restrict : prevents cascade cycle via Module→Question
            // SelectedOptionId → Restrict : nullable FK, never cascade

            builder.Entity<UserAnswer>()
                .HasOne(a => a.Session)
                .WithMany(s => s.Answers)
                .HasForeignKey(a => a.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<UserAnswer>()
                .HasOne(a => a.Question)
                .WithMany(q => q.UserAnswers)
                .HasForeignKey(a => a.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<UserAnswer>()
                .HasOne(a => a.SelectedOption)
                .WithMany(o => o.UserAnswers)
                .HasForeignKey(a => a.SelectedOptionId)
                .OnDelete(DeleteBehavior.Restrict);

            // ─── UserOverallResult: unique index on UserId ───────────────────────────
            builder.Entity<UserOverallResult>()
                .HasIndex(r => r.UserId)
                .IsUnique()
                .HasDatabaseName("IX_UserOverallResult_UserId_Unique");

            // UserOverallResult.TotalPercentage precision
            builder.Entity<UserOverallResult>()
                .Property(r => r.TotalPercentage)
                .HasPrecision(5, 2);

            // ─── Seed Data — 8 Modules ───────────────────────────────────────────────
            // IMPORTANT: Never use DateTime.UtcNow in HasData — use fixed dates
            builder.Entity<Module>().HasData(
                new Module
                {
                    Id = 1,
                    NameAr = "أساسيات الإعلام الرقمي بمجتمعات التعلم الإلكترونية",
                    NameEn = "Digital Media Fundamentals",
                    OrderIndex = 1,
                    IsActive = true
                },
                new Module
                {
                    Id = 2,
                    NameAr = "إنتاج المحتوى الإعلامي الرقمي",
                    NameEn = "Digital Content Production",
                    OrderIndex = 2,
                    IsActive = true
                },
                new Module
                {
                    Id = 3,
                    NameAr = "استخدام وسائل التواصل الرقمي",
                    NameEn = "Digital Communication Tools",
                    OrderIndex = 3,
                    IsActive = true
                },
                new Module
                {
                    Id = 4,
                    NameAr = "إنشاء شبكة مهنية رقمية",
                    NameEn = "Professional Digital Network",
                    OrderIndex = 4,
                    IsActive = true
                },
                new Module
                {
                    Id = 5,
                    NameAr = "حماية الخصوصية والأمن الرقمي",
                    NameEn = "Privacy & Digital Security",
                    OrderIndex = 5,
                    IsActive = true
                },
                new Module
                {
                    Id = 6,
                    NameAr = "التقييم النقدي لمصداقية المحتوى",
                    NameEn = "Critical Content Evaluation",
                    OrderIndex = 6,
                    IsActive = true
                },
                new Module
                {
                    Id = 7,
                    NameAr = "المواطنة الرقمية والأخلاقيات",
                    NameEn = "Digital Citizenship & Ethics",
                    OrderIndex = 7,
                    IsActive = true
                },
                new Module
                {
                    Id = 8,
                    NameAr = "استخدام الذكاء الاصطناعي في الإعلام",
                    NameEn = "AI in Media",
                    OrderIndex = 8,
                    IsActive = true
                }
            );
        }
    }
}

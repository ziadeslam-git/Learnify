using Learnify.Data;
using Learnify.Models;
using Learnify.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Learnify.Services
{
    /// <summary>
    /// Handles all scoring logic for module sessions and overall results.
    /// Kept as a static class since it has no state to inject.
    /// </summary>
    public static class ScoringService
    {
        // ─── Level Labels ────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the Arabic level label for a single module based on percentage score.
        /// </summary>
        public static string GetModuleLevel(decimal percentage)
        {
            return percentage switch
            {
                >= 80 => "ممتاز",
                >= 60 => "جيد",
                >= 40 => "مقبول",
                _     => "يحتاج تحسين"
            };
        }

        /// <summary>
        /// Returns the Arabic overall proficiency label based on total percentage score.
        /// </summary>
        public static string GetOverallLevel(decimal percentage)
        {
            return percentage switch
            {
                >= 80 => "مرتفعة المهارات الرقمية",
                >= 60 => "متوسطة المهارات الرقمية",
                >= 40 => "مهاراتك الرقمية في مرحلة النمو",
                _     => "تحتاج تأهيل رقمي شامل"
            };
        }

        // ─── Session Completion ──────────────────────────────────────────────────────

        /// <summary>
        /// Finalises a module session by computing Score, Percentage, Level, Status, and CompletedAt.
        /// Mutates the session object in place — caller is responsible for saving to DB.
        /// </summary>
        public static void CompleteSession(UserModuleSession session, List<UserAnswer> answers)
        {
            int correctCount = answers.Count(a => a.IsCorrect);

            session.Score       = correctCount;
            session.Percentage  = session.MaxScore > 0
                                    ? Math.Round((decimal)correctCount / session.MaxScore * 100, 2)
                                    : 0m;
            session.Level       = GetModuleLevel(session.Percentage.Value);
            session.Status      = SessionStatus.Completed;
            session.CompletedAt = DateTime.UtcNow;
        }

        // ─── Overall Result Builder ──────────────────────────────────────────────────

        /// <summary>
        /// Builds (or rebuilds) a <see cref="UserOverallResult"/> from a list of completed sessions.
        /// Does NOT save to DB — caller is responsible.
        /// </summary>
        public static UserOverallResult BuildOverallResult(string userId, List<UserModuleSession> completedSessions)
        {
            int totalScore    = completedSessions.Sum(s => s.Score ?? 0);
            int maxScore      = completedSessions.Sum(s => s.MaxScore);
            decimal pct       = maxScore > 0
                                    ? Math.Round((decimal)totalScore / maxScore * 100, 2)
                                    : 0m;

            return new UserOverallResult
            {
                UserId          = userId,
                TotalScore      = totalScore,
                MaxScore        = maxScore,
                TotalPercentage = pct,
                OverallLevel    = GetOverallLevel(pct),
                CompletedAt     = DateTime.UtcNow
            };
        }

        // ─── Progress Reset ──────────────────────────────────────────────────────────

        /// <summary>
        /// Deletes all quiz data for a user so they can retake the entire assessment.
        /// Wrapped in a transaction: UserOverallResult → UserAnswers → UserModuleSessions.
        /// </summary>
        public static async Task ResetUserProgress(AppDbContext db, string userId)
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                // 1. Remove overall result
                var overall = await db.UserOverallResults
                    .FirstOrDefaultAsync(r => r.UserId == userId);
                if (overall is not null)
                    db.UserOverallResults.Remove(overall);

                // 2. Collect all session IDs for this user
                var sessionIds = await db.UserModuleSessions
                    .Where(s => s.UserId == userId)
                    .Select(s => s.Id)
                    .ToListAsync();

                // 3. Remove all answers belonging to those sessions
                if (sessionIds.Count > 0)
                {
                    var answers = await db.UserAnswers
                        .Where(a => sessionIds.Contains(a.SessionId))
                        .ToListAsync();
                    db.UserAnswers.RemoveRange(answers);
                }

                // 4. Remove all sessions
                var sessions = await db.UserModuleSessions
                    .Where(s => s.UserId == userId)
                    .ToListAsync();
                db.UserModuleSessions.RemoveRange(sessions);

                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}

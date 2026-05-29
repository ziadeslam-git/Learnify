using System.Text.Json;
using Learnify.Data;
using Learnify.Helpers;
using Learnify.Models;
using Learnify.Models.Enums;
using Learnify.Services;
using Learnify.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Learnify.Controllers
{
    [Authorize]
    [Route("quiz")]
    public class QuizController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public QuizController(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        [HttpPost("start/{moduleId:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Start(int moduleId)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }

            var module = await _db.Modules
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == moduleId && m.IsActive);
            if (module is null)
            {
                return NotFound();
            }

            var existingSession = await _db.UserModuleSessions
                .Include(s => s.Answers)
                .FirstOrDefaultAsync(s => s.UserId == userId && s.ModuleId == moduleId && s.Status == SessionStatus.InProgress);

            if (existingSession is not null)
            {
                _db.UserAnswers.RemoveRange(existingSession.Answers);
                _db.UserModuleSessions.Remove(existingSession);
                await _db.SaveChangesAsync();
            }

            var questionIds = await _db.Questions
                .AsNoTracking()
                .Where(q => q.ModuleId == moduleId && q.IsActive)
                .OrderBy(q => q.OrderIndex)
                .Select(q => q.Id)
                .ToListAsync();

            if (questionIds.Count == 0)
            {
                TempData["QuizError"] = "لا توجد أسئلة متاحة لهذا الموديول حالياً.";
                return RedirectToAction("Detail", "Modules", new { id = moduleId });
            }

            var session = new UserModuleSession
            {
                UserId = userId,
                ModuleId = moduleId,
                Status = SessionStatus.InProgress,
                MaxScore = questionIds.Count
            };

            _db.UserModuleSessions.Add(session);
            await _db.SaveChangesAsync();

            SetInt(SessionKeys.QuizSessionId, session.Id);
            SetInt(SessionKeys.QuizModuleId, moduleId);
            SetInt(SessionKeys.QuizCurrentIndex, 0);
            SetJson(SessionKeys.QuizQuestionIds, questionIds);

            foreach (var questionId in questionIds)
            {
                HttpContext.Session.Remove(GetOptionOrderKey(questionId));
            }

            return RedirectToAction(nameof(Question), new { moduleId });
        }

        [HttpGet("{moduleId:int}/question")]
        public async Task<IActionResult> Question(int moduleId)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }

            var sessionId = GetInt(SessionKeys.QuizSessionId);
            var sessionModuleId = GetInt(SessionKeys.QuizModuleId);
            var currentIndex = GetInt(SessionKeys.QuizCurrentIndex);
            var questionIds = GetJson<List<int>>(SessionKeys.QuizQuestionIds);

            if (sessionId is null || sessionModuleId != moduleId || currentIndex is null || questionIds is null || questionIds.Count == 0)
            {
                return RedirectToAction("Detail", "Modules", new { id = moduleId });
            }

            if (currentIndex.Value < 0 || currentIndex.Value >= questionIds.Count)
            {
                return RedirectToAction("Detail", "Modules", new { id = moduleId });
            }

            var activeSession = await _db.UserModuleSessions
                .AsNoTracking()
                .AnyAsync(s => s.Id == sessionId.Value && s.UserId == userId && s.ModuleId == moduleId && s.Status == SessionStatus.InProgress);

            if (!activeSession)
            {
                ClearQuizSessionData(questionIds);
                return RedirectToAction("Detail", "Modules", new { id = moduleId });
            }

            var question = await _db.Questions
                .AsNoTracking()
                .Include(q => q.Module)
                .Include(q => q.Options)
                .FirstOrDefaultAsync(q => q.Id == questionIds[currentIndex.Value] && q.ModuleId == moduleId && q.IsActive);

            if (question is null)
            {
                return RedirectToAction("Detail", "Modules", new { id = moduleId });
            }

            var optionOrderKey = GetOptionOrderKey(question.Id);
            var orderedOptionIds = GetJson<List<int>>(optionOrderKey);
            if (orderedOptionIds is null || orderedOptionIds.Count != question.Options.Count)
            {
                orderedOptionIds = question.Options
                    .OrderBy(_ => Random.Shared.Next())
                    .Select(o => o.Id)
                    .ToList();
                SetJson(optionOrderKey, orderedOptionIds);
            }

            var options = question.Options
                .ToDictionary(o => o.Id);

            var model = new QuizQuestionVM
            {
                ModuleId = moduleId,
                SessionId = sessionId.Value,
                QuestionId = question.Id,
                QuestionText = question.TextAr,
                CurrentNumber = currentIndex.Value + 1,
                TotalCount = questionIds.Count,
                ProgressPercentage = questionIds.Count > 0
                    ? (int)Math.Round((currentIndex.Value / (decimal)questionIds.Count) * 100m)
                    : 0,
                ModuleNameAr = question.Module.NameAr,
                Options = orderedOptionIds
                    .Where(options.ContainsKey)
                    .Select((id, index) => new OptionVM
                    {
                        Id = id,
                        TextAr = options[id].TextAr,
                        OrderIndex = index + 1
                    })
                    .ToList()
            };

            return View(model);
        }

        [HttpPost("{moduleId:int}/answer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Answer(int moduleId, int sessionId, int questionId, int? selectedOptionId)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }

            var session = await _db.UserModuleSessions
                .FirstOrDefaultAsync(s => s.Id == sessionId && s.ModuleId == moduleId && s.UserId == userId);

            if (session is null)
            {
                return RedirectToAction("Detail", "Modules", new { id = moduleId });
            }

            var alreadyAnswered = await _db.UserAnswers
                .AnyAsync(a => a.SessionId == sessionId && a.QuestionId == questionId);
            if (alreadyAnswered)
            {
                return RedirectToAction(nameof(Question), new { moduleId });
            }

            QuestionOption? selectedOption = null;
            if (selectedOptionId.HasValue)
            {
                selectedOption = await _db.QuestionOptions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(o => o.Id == selectedOptionId.Value && o.QuestionId == questionId);
            }

            var answer = new UserAnswer
            {
                SessionId = sessionId,
                QuestionId = questionId,
                SelectedOptionId = selectedOption?.Id,
                IsCorrect = selectedOption?.IsCorrect == true
            };

            _db.UserAnswers.Add(answer);
            await _db.SaveChangesAsync();

            var questionIds = GetJson<List<int>>(SessionKeys.QuizQuestionIds) ?? new List<int>();
            var currentIndex = GetInt(SessionKeys.QuizCurrentIndex) ?? 0;
            currentIndex++;
            SetInt(SessionKeys.QuizCurrentIndex, currentIndex);

            if (currentIndex < questionIds.Count)
            {
                return RedirectToAction(nameof(Question), new { moduleId });
            }

            var answers = await _db.UserAnswers
                .Where(a => a.SessionId == sessionId)
                .ToListAsync();

            ScoringService.CompleteSession(session, answers);
            await _db.SaveChangesAsync();

            var activeModuleCount = await _db.Modules.CountAsync(m => m.IsActive);
            var completedSessions = await _db.UserModuleSessions
                .Where(s => s.UserId == userId && s.Status == SessionStatus.Completed)
                .OrderByDescending(s => s.CompletedAt)
                .ToListAsync();

            if (completedSessions
                .Select(s => s.ModuleId)
                .Distinct()
                .Count() == activeModuleCount)
            {
                var existingOverall = await _db.UserOverallResults
                    .FirstOrDefaultAsync(r => r.UserId == userId);
                if (existingOverall is not null)
                {
                    _db.UserOverallResults.Remove(existingOverall);
                    await _db.SaveChangesAsync();
                }

                var overall = ScoringService.BuildOverallResult(
                    userId,
                    completedSessions
                        .GroupBy(s => s.ModuleId)
                        .Select(g => g.OrderByDescending(x => x.CompletedAt).First())
                        .ToList());

                _db.UserOverallResults.Add(overall);
                await _db.SaveChangesAsync();
            }

            ClearQuizSessionData(questionIds);
            return RedirectToAction(nameof(Result), new { moduleId });
        }

        [HttpGet("{moduleId:int}/result")]
        public async Task<IActionResult> Result(int moduleId)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }

            var session = await _db.UserModuleSessions
                .AsNoTracking()
                .Include(s => s.Module)
                .Where(s => s.UserId == userId && s.ModuleId == moduleId && s.Status == SessionStatus.Completed)
                .OrderByDescending(s => s.CompletedAt)
                .ThenByDescending(s => s.Id)
                .FirstOrDefaultAsync();

            if (session is null)
            {
                return RedirectToAction("Detail", "Modules", new { id = moduleId });
            }

            var answers = await _db.UserAnswers
                .AsNoTracking()
                .Where(a => a.SessionId == session.Id)
                .Include(a => a.Question)
                    .ThenInclude(q => q.Options)
                .Include(a => a.SelectedOption)
                .OrderBy(a => a.Question.OrderIndex)
                .ToListAsync();

            var activeModuleCount = await _db.Modules.CountAsync(m => m.IsActive);
            var completedModuleCount = await _db.UserModuleSessions
                .AsNoTracking()
                .Where(s => s.UserId == userId && s.Status == SessionStatus.Completed)
                .Select(s => s.ModuleId)
                .Distinct()
                .CountAsync();

            var overallResult = completedModuleCount == activeModuleCount
                ? await _db.UserOverallResults.AsNoTracking().FirstOrDefaultAsync(r => r.UserId == userId)
                : null;

            var model = new QuizResultVM
            {
                ModuleId = moduleId,
                ModuleNameAr = session.Module.NameAr,
                Score = session.Score ?? 0,
                MaxScore = session.MaxScore,
                Percentage = session.Percentage ?? 0m,
                Level = session.Level ?? string.Empty,
                LevelColor = GetLevelColorClass(session.Level),
                IsOverallComplete = overallResult is not null,
                OverallLevel = overallResult?.OverallLevel,
                OverallPercentage = overallResult?.TotalPercentage,
                Answers = answers.Select(answer =>
                {
                    var correctAnswer = answer.Question.Options.FirstOrDefault(o => o.IsCorrect);
                    return new AnswerReviewVM
                    {
                        QuestionText = answer.Question.TextAr,
                        SelectedAnswerText = answer.SelectedOption?.TextAr,
                        CorrectAnswerText = correctAnswer?.TextAr ?? string.Empty,
                        IsCorrect = answer.IsCorrect
                    };
                }).ToList()
            };

            return View(model);
        }

        private int? GetInt(string key) => HttpContext.Session.GetInt32(key);

        private void SetInt(string key, int value) => HttpContext.Session.SetInt32(key, value);

        private T? GetJson<T>(string key)
        {
            var data = HttpContext.Session.GetString(key);
            return string.IsNullOrWhiteSpace(data)
                ? default
                : JsonSerializer.Deserialize<T>(data);
        }

        private void SetJson<T>(string key, T value)
        {
            HttpContext.Session.SetString(key, JsonSerializer.Serialize(value));
        }

        private void ClearQuizSessionData(IEnumerable<int> questionIds)
        {
            HttpContext.Session.Remove(SessionKeys.QuizSessionId);
            HttpContext.Session.Remove(SessionKeys.QuizQuestionIds);
            HttpContext.Session.Remove(SessionKeys.QuizCurrentIndex);
            HttpContext.Session.Remove(SessionKeys.QuizModuleId);

            foreach (var questionId in questionIds)
            {
                HttpContext.Session.Remove(GetOptionOrderKey(questionId));
            }
        }

        private static string GetOptionOrderKey(int questionId) => $"Quiz_OptionOrder_{questionId}";

        private static string GetLevelColorClass(string? level)
        {
            return level switch
            {
                "ممتاز" => "success",
                "جيد" => "warning",
                "مقبول" => "orange",
                "يحتاج تحسين" => "danger",
                _ => "secondary"
            };
        }
    }
}

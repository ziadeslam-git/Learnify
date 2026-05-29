using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Learnify.Data;
using Learnify.Models;
using Learnify.Models.Enums;
using Microsoft.AspNetCore.Identity;

namespace Learnify.Controllers
{
    [Authorize]
    public class LearningController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly Microsoft.AspNetCore.Hosting.IWebHostEnvironment _env;

        public LearningController(AppDbContext context, UserManager<ApplicationUser> userManager, Microsoft.AspNetCore.Hosting.IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        public static readonly IReadOnlyList<LearningModuleViewModel> Modules = LearningModulesData.GetModules();

        private async Task<List<LearningModuleViewModel>> GetUserModulesAsync()
        {
            var userId = _userManager.GetUserId(User);
            var sessions = _context.UserModuleSessions
                .Where(s => s.UserId == userId)
                .ToList();

            var userModules = new List<LearningModuleViewModel>();

            for (int i = 0; i < Modules.Count; i++)
            {
                var staticModule = Modules[i];
                var session = sessions.FirstOrDefault(s => s.ModuleId == staticModule.Id);
                
                var status = LearningStatus.Locked;
                var progress = 0;

                if (session != null)
                {
                    if (session.Status == SessionStatus.Completed)
                    {
                        status = LearningStatus.Completed;
                        progress = 100;
                    }
                    else if (session.Status == SessionStatus.InProgress)
                    {
                        status = LearningStatus.Current;
                        // Just an arbitrary progress for in progress
                        progress = 50; 
                    }
                }
                else if (i == 0 || sessions.Any(s => s.ModuleId == Modules[i-1].Id && s.Status == SessionStatus.Completed))
                {
                    // Unlocked if it's the first module, or the previous module is completed
                    status = LearningStatus.Current;
                }

                userModules.Add(new LearningModuleViewModel
                {
                    Id = staticModule.Id,
                    Title = staticModule.Title,
                    ShortTitle = staticModule.ShortTitle,
                    Icon = staticModule.Icon,
                    Duration = staticModule.Duration,
                    Progress = progress,
                    Status = status,
                    HeroImage = staticModule.HeroImage,
                    Summary = staticModule.Summary,
                    Objectives = staticModule.Objectives,
                    Sections = staticModule.Sections,
                    Quiz = staticModule.Quiz
                });
            }

            return userModules;
        }

        public async Task<IActionResult> Index()
        {
            var userModules = await GetUserModulesAsync();
            return View(userModules);
        }

        public async Task<IActionResult> Module(int id = 1)
        {
            var userModules = await GetUserModulesAsync();
            var module = userModules.FirstOrDefault(m => m.Id == id) ?? userModules[0];
            var previous = userModules.LastOrDefault(m => m.Id < module.Id);
            var next = userModules.FirstOrDefault(m => m.Id > module.Id);

            var viewModel = new LearningModulePageViewModel(userModules, module, previous, next);

            // Check if a custom static CSHTML view exists for this module
            var customViewPath = Path.Combine(_env.ContentRootPath, "Views", "Modules", "Content", $"Module{id}.cshtml");
            if (System.IO.File.Exists(customViewPath))
            {
                return View($"~/Views/Modules/Content/Module{id}.cshtml", viewModel);
            }

            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> SaveQuizResult(int moduleId, int score)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var session = _context.UserModuleSessions
                .FirstOrDefault(s => s.UserId == userId && s.ModuleId == moduleId);

            if (session == null)
            {
                session = new UserModuleSession
                {
                    UserId = userId,
                    ModuleId = moduleId,
                    StartedAt = DateTime.UtcNow,
                    Status = SessionStatus.Completed,
                    Score = score,
                    MaxScore = 100,
                    Percentage = score,
                    Level = score >= 80 ? "ممتاز" : score >= 60 ? "جيد جداً" : score >= 40 ? "جيد" : "مبتدئ",
                    CompletedAt = DateTime.UtcNow
                };
                _context.UserModuleSessions.Add(session);
            }
            else
            {
                session.Status = SessionStatus.Completed;
                session.Score = score;
                session.Percentage = score;
                session.Level = score >= 80 ? "ممتاز" : score >= 60 ? "جيد جداً" : score >= 40 ? "جيد" : "مبتدئ";
                session.CompletedAt = DateTime.UtcNow;
                _context.UserModuleSessions.Update(session);
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, score, level = session.Level });
        }
    }

    public enum LearningStatus
    {
        Completed,
        Current,
        Locked
    }

    public class LearningModuleViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string ShortTitle { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Duration { get; set; } = string.Empty;
        public int Progress { get; set; }
        public LearningStatus Status { get; set; }
        public string HeroImage { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public IReadOnlyList<string> Objectives { get; set; } = Array.Empty<string>();
        public IReadOnlyList<LearningSectionViewModel> Sections { get; set; } = Array.Empty<LearningSectionViewModel>();
        public IReadOnlyList<QuizQuestionViewModel> Quiz { get; set; } = Array.Empty<QuizQuestionViewModel>();
    }

    public record LearningSectionViewModel(
        string Anchor,
        string Heading,
        IReadOnlyList<string> Paragraphs,
        string? Image = null);

    public record QuizQuestionViewModel(
        string Text,
        IReadOnlyList<string> Options,
        int CorrectIndex);

    public record LearningModulePageViewModel(
        IReadOnlyList<LearningModuleViewModel> Modules,
        LearningModuleViewModel Current,
        LearningModuleViewModel? Previous,
        LearningModuleViewModel? Next);
}

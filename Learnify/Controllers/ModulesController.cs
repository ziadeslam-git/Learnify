using Learnify.Data;
using Learnify.Models;
using Learnify.Models.Enums;
using Learnify.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Learnify.Controllers
{
    [Authorize]
    [Route("modules")]
    public class ModulesController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public ModulesController(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }

            var modules = await _db.Modules
                .AsNoTracking()
                .Where(m => m.IsActive)
                .OrderBy(m => m.OrderIndex)
                .ToListAsync();

            var completedSessions = await _db.UserModuleSessions
                .AsNoTracking()
                .Where(s => s.UserId == userId && s.Status == SessionStatus.Completed)
                .ToListAsync();

            var sessionLookup = completedSessions
                .GroupBy(s => s.ModuleId)
                .Select(g => g
                    .OrderByDescending(x => x.CompletedAt)
                    .ThenByDescending(x => x.Id)
                    .First())
                .ToDictionary(s => s.ModuleId);

            var model = modules.Select(module =>
            {
                sessionLookup.TryGetValue(module.Id, out var session);
                return new ModuleCardVM
                {
                    Id = module.Id,
                    NameAr = module.NameAr,
                    IconClass = module.IconClass,
                    OrderIndex = module.OrderIndex,
                    HasCompleted = session is not null,
                    LastScore = session?.Score,
                    MaxScore = session?.MaxScore ?? 0,
                    LastPercentage = session?.Percentage,
                    LastLevel = session?.Level,
                    LevelColorClass = GetLevelColorClass(session?.Level)
                };
            }).ToList();

            return View(model);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Detail(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null)
            {
                return Challenge();
            }

            var module = await _db.Modules
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id && m.IsActive);

            if (module is null)
            {
                return NotFound();
            }

            var lastSession = await _db.UserModuleSessions
                .AsNoTracking()
                .Where(s => s.UserId == userId && s.ModuleId == id && s.Status == SessionStatus.Completed)
                .OrderByDescending(s => s.CompletedAt)
                .ThenByDescending(s => s.Id)
                .FirstOrDefaultAsync();

            var questionCount = await _db.Questions
                .AsNoTracking()
                .CountAsync(q => q.ModuleId == id && q.IsActive);

            var model = new ModuleDetailVM
            {
                Id = module.Id,
                NameAr = module.NameAr,
                NameEn = module.NameEn,
                QuestionCount = questionCount,
                HasCompleted = lastSession is not null,
                LastScore = lastSession?.Score,
                LastPercentage = lastSession?.Percentage,
                LastLevel = lastSession?.Level
            };

            return View(model);
        }

        private static string GetLevelColorClass(string? level)
        {
            return level switch
            {
                "ممتاز" => "bg-success-subtle text-success",
                "جيد" => "bg-warning-subtle text-warning-emphasis",
                "مقبول" => "bg-warning-subtle text-warning-emphasis",
                "يحتاج تحسين" => "bg-danger-subtle text-danger",
                _ => "bg-secondary-subtle text-secondary"
            };
        }
    }
}

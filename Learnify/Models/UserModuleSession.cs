using Learnify.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Learnify.Models
{
    public class UserModuleSession
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public int ModuleId { get; set; }

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;

        public DateTime? CompletedAt { get; set; }

        public int? Score { get; set; }

        public int MaxScore { get; set; } = 5;

        [Column(TypeName = "decimal(5,2)")]
        public decimal? Percentage { get; set; }

        [MaxLength(50)]
        public string? Level { get; set; }

        public SessionStatus Status { get; set; } = SessionStatus.InProgress;

        public int? TimeTakenSeconds { get; set; }

        // Navigation properties
        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } = null!;

        [ForeignKey(nameof(ModuleId))]
        public Module Module { get; set; } = null!;

        public ICollection<UserAnswer> Answers { get; set; } = new List<UserAnswer>();
    }
}

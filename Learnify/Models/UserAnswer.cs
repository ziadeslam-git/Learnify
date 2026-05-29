using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Learnify.Models
{
    public class UserAnswer
    {
        public int Id { get; set; }

        [Required]
        public int SessionId { get; set; }

        [Required]
        public int QuestionId { get; set; }

        // Nullable — null means the user skipped this question
        public int? SelectedOptionId { get; set; }

        /// <summary>
        /// Denormalized flag for fast score calculation without re-joining options.
        /// </summary>
        public bool IsCorrect { get; set; }

        public DateTime AnsweredAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey(nameof(SessionId))]
        public UserModuleSession Session { get; set; } = null!;

        [ForeignKey(nameof(QuestionId))]
        public Question Question { get; set; } = null!;

        [ForeignKey(nameof(SelectedOptionId))]
        public QuestionOption? SelectedOption { get; set; }
    }
}

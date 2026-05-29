using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Learnify.Models
{
    public class QuestionOption
    {
        public int Id { get; set; }

        [Required]
        public int QuestionId { get; set; }

        [Required]
        [MaxLength(500)]
        public string TextAr { get; set; } = string.Empty;

        public bool IsCorrect { get; set; } = false;

        [Required]
        public int OrderIndex { get; set; }

        // Navigation properties
        [ForeignKey(nameof(QuestionId))]
        public Question Question { get; set; } = null!;
        public ICollection<UserAnswer> UserAnswers { get; set; } = new List<UserAnswer>();
    }
}

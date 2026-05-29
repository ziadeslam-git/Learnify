using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Learnify.Models
{
    public class UserOverallResult
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Sum of correct answers across all 8 modules (max 40).
        /// </summary>
        public int TotalScore { get; set; }

        public int MaxScore { get; set; } = 40;

        [Column(TypeName = "decimal(5,2)")]
        public decimal TotalPercentage { get; set; }

        [Required]
        [MaxLength(100)]
        public string OverallLevel { get; set; } = string.Empty;

        public DateTime CompletedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } = null!;
    }
}

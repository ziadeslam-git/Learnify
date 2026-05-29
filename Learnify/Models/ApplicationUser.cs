using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Learnify.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [MaxLength(200)]
        public string DisplayName { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? ProfilePicture { get; set; }

        [MaxLength(100)]
        public string? GoogleId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LastLoginAt { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public ICollection<UserModuleSession> Sessions { get; set; } = new List<UserModuleSession>();
        public UserOverallResult? OverallResult { get; set; }
    }
}

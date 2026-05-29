using System.ComponentModel.DataAnnotations;

namespace Learnify.Models
{
    public class Module
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(300)]
        public string NameAr { get; set; } = string.Empty;

        [Required]
        [MaxLength(300)]
        public string NameEn { get; set; } = string.Empty;

        [Required]
        public int OrderIndex { get; set; }

        [MaxLength(100)]
        public string? IconClass { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public ICollection<Question> Questions { get; set; } = new List<Question>();
        public ICollection<UserModuleSession> Sessions { get; set; } = new List<UserModuleSession>();
    }
}

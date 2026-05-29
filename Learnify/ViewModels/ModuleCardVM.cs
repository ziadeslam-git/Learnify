namespace Learnify.ViewModels
{
    public class ModuleCardVM
    {
        public int Id { get; set; }
        public string NameAr { get; set; } = string.Empty;
        public string? IconClass { get; set; }
        public int OrderIndex { get; set; }
        public bool HasCompleted { get; set; }
        public int? LastScore { get; set; }
        public int MaxScore { get; set; }
        public decimal? LastPercentage { get; set; }
        public string? LastLevel { get; set; }
        public string LevelColorClass { get; set; } = string.Empty;
    }
}

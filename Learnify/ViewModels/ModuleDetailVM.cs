namespace Learnify.ViewModels
{
    public class ModuleDetailVM
    {
        public int Id { get; set; }
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public int QuestionCount { get; set; }
        public bool HasCompleted { get; set; }
        public int? LastScore { get; set; }
        public decimal? LastPercentage { get; set; }
        public string? LastLevel { get; set; }
    }
}

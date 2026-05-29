namespace Learnify.ViewModels
{
    public class QuizQuestionVM
    {
        public int ModuleId { get; set; }
        public int SessionId { get; set; }
        public int QuestionId { get; set; }
        public string QuestionText { get; set; } = string.Empty;
        public List<OptionVM> Options { get; set; } = new();
        public int CurrentNumber { get; set; }
        public int TotalCount { get; set; }
        public int ProgressPercentage { get; set; }
        public string ModuleNameAr { get; set; } = string.Empty;
    }

    public class OptionVM
    {
        public int Id { get; set; }
        public string TextAr { get; set; } = string.Empty;
        public int OrderIndex { get; set; }
    }
}

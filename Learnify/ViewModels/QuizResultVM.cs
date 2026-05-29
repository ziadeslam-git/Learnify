namespace Learnify.ViewModels
{
    public class QuizResultVM
    {
        public int ModuleId { get; set; }
        public string ModuleNameAr { get; set; } = string.Empty;
        public int Score { get; set; }
        public int MaxScore { get; set; }
        public decimal Percentage { get; set; }
        public string Level { get; set; } = string.Empty;
        public string LevelColor { get; set; } = string.Empty;
        public List<AnswerReviewVM> Answers { get; set; } = new();
        public bool IsOverallComplete { get; set; }
        public string? OverallLevel { get; set; }
        public decimal? OverallPercentage { get; set; }
    }

    public class AnswerReviewVM
    {
        public string QuestionText { get; set; } = string.Empty;
        public string? SelectedAnswerText { get; set; }
        public string CorrectAnswerText { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }
}

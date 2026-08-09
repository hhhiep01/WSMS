using Domain.Enums;

namespace Domain.Entity
{
    public class TaskEvaluation : Base
    {
        public Guid Id { get; set; }
        public Guid TaskId { get; set; }
        public WorkTask Task { get; set; } = null!;
        public Guid EvaluatorId { get; set; }
        public UserAccount Evaluator { get; set; } = null!;
        public int EvaluationRound { get; set; }
        public decimal ProgressPercent { get; set; }
        public decimal QualityPercent { get; set; }
        public decimal ActualScore { get; set; }
        public decimal ConvertedScore { get; set; }
        public EvaluationDecision Decision { get; set; }
        public string? Comment { get; set; }
        public bool IsFinal { get; set; }
        public DateTime EvaluatedAt { get; set; }
    }
}

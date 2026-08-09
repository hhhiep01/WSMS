using Domain.Enums;

namespace Application.Response.TaskEvaluation
{
    public class TaskEvaluationResponse
    {
        public Guid Id { get; set; }
        public Guid TaskId { get; set; }
        public Guid EvaluatorId { get; set; }
        public string? EvaluatorName { get; set; }
        public int EvaluationRound { get; set; }
        public decimal ProgressPercent { get; set; }
        public decimal QualityPercent { get; set; }
        public decimal ActualScore { get; set; }
        public decimal ConvertedScore { get; set; }
        public EvaluationDecision Decision { get; set; }
        public string? Comment { get; set; }
        public bool IsFinal { get; set; }
        public DateTime EvaluatedAt { get; set; }

        public static TaskEvaluationResponse FromEntity(Domain.Entity.TaskEvaluation evaluation)
        {
            return new TaskEvaluationResponse
            {
                Id = evaluation.Id,
                TaskId = evaluation.TaskId,
                EvaluatorId = evaluation.EvaluatorId,
                EvaluatorName = evaluation.Evaluator?.FullName,
                EvaluationRound = evaluation.EvaluationRound,
                ProgressPercent = evaluation.ProgressPercent,
                QualityPercent = evaluation.QualityPercent,
                ActualScore = evaluation.ActualScore,
                ConvertedScore = evaluation.ConvertedScore,
                Decision = evaluation.Decision,
                Comment = evaluation.Comment,
                IsFinal = evaluation.IsFinal,
                EvaluatedAt = evaluation.EvaluatedAt
            };
        }
    }
}

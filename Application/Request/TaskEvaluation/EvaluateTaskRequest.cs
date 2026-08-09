using Domain.Enums;

namespace Application.Request.TaskEvaluation
{
    public class EvaluateTaskRequest
    {
        public decimal ProgressPercent { get; set; }
        public decimal QualityPercent { get; set; }
        public string? Comment { get; set; }
        public EvaluationDecision? Decision { get; set; }
    }
}

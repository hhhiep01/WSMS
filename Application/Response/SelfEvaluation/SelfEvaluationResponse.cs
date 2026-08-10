using Domain.Enums;

namespace Application.Response.SelfEvaluation
{
    public class SelfEvaluationResponse
    {
        public Guid PeriodId { get; set; }
        public decimal TotalMaxScore { get; set; }
        public decimal TotalSelfScore { get; set; }
        public List<SelfEvaluationCriterionResponse> Criteria { get; set; } = [];
    }

    public class SelfEvaluationCriterionResponse
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public CriterionType CriterionType { get; set; }
        public decimal MaxScore { get; set; }
        public int SortOrder { get; set; }
        public bool? IsMet { get; set; }
        public decimal? SelfScore { get; set; }
        public string? SelfNote { get; set; }
        public List<SelfEvaluationCriterionResponse> Children { get; set; } = [];
    }
}

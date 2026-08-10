namespace Application.Request.SelfEvaluation
{
    public class SaveSelfEvaluationRequest
    {
        public List<SaveSelfCriterionScoreRequest> Criteria { get; set; } = [];
    }

    public class SaveSelfCriterionScoreRequest
    {
        public Guid CriterionId { get; set; }
        public bool IsMet { get; set; }
        public decimal SelfScore { get; set; }
        public string? SelfNote { get; set; }
    }
}

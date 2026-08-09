namespace Application.Request.TaskEvidence
{
    public class UpdateTaskEvidenceRequest
    {
        public string? DocumentNumber { get; set; }
        public DateOnly? DocumentDate { get; set; }
        public string? Description { get; set; }
        public string? FileUrl { get; set; }
    }
}

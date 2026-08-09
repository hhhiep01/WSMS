using Domain.Enums;

namespace Application.Request.TaskEvidence
{
    public class CreateTaskEvidenceRequest
    {
        public EvidenceType EvidenceType { get; set; }
        public string? DocumentNumber { get; set; }
        public DateOnly? DocumentDate { get; set; }
        public string? Description { get; set; }
        public string? FileUrl { get; set; }
    }
}

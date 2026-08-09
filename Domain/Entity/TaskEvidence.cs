using Domain.Enums;

namespace Domain.Entity
{
    public class TaskEvidence : Base
    {
        public Guid Id { get; set; }
        public Guid TaskId { get; set; }
        public WorkTask Task { get; set; } = null!;
        public EvidenceType EvidenceType { get; set; }
        public string? DocumentNumber { get; set; }
        public DateOnly? DocumentDate { get; set; }
        public string? Description { get; set; }
        public string? FileName { get; set; }
        public string? FileUrl { get; set; }
        public string? ContentType { get; set; }
        public long? FileSize { get; set; }
        public Guid UploadedBy { get; set; }
        public UserAccount Uploader { get; set; } = null!;
    }
}

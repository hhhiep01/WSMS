using Domain.Enums;

namespace Application.Response.TaskEvidence
{
    public class TaskEvidenceResponse
    {
        public Guid Id { get; set; }
        public Guid TaskId { get; set; }
        public string EvidenceType { get; set; } = string.Empty;
        public string? DocumentNumber { get; set; }
        public DateOnly? DocumentDate { get; set; }
        public string? Description { get; set; }
        public string? FileName { get; set; }
        public string? FileUrl { get; set; }
        public string? ContentType { get; set; }
        public long? FileSize { get; set; }
        public Guid UploadedBy { get; set; }
        public string? UploadedByName { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public static TaskEvidenceResponse FromEntity(Domain.Entity.TaskEvidence evidence)
        {
            return new TaskEvidenceResponse
            {
                Id = evidence.Id,
                TaskId = evidence.TaskId,
                EvidenceType = evidence.EvidenceType.ToString(),
                DocumentNumber = evidence.DocumentNumber,
                DocumentDate = evidence.DocumentDate,
                Description = evidence.Description,
                FileName = evidence.FileName,
                FileUrl = evidence.EvidenceType == Domain.Enums.EvidenceType.FILE ? null : evidence.FileUrl,
                ContentType = evidence.ContentType,
                FileSize = evidence.FileSize,
                UploadedBy = evidence.UploadedBy,
                UploadedByName = evidence.Uploader?.FullName,
                CreatedAt = evidence.CreatedDate,
                UpdatedAt = evidence.ModifiedDate
            };
        }
    }
}

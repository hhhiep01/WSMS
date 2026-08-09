using Microsoft.AspNetCore.Http;

namespace Application.Request.TaskEvidence
{
    public class UploadTaskEvidenceRequest
    {
        public IFormFile? File { get; set; }
        public string? Description { get; set; }
    }
}

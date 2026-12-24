using Microsoft.AspNetCore.Http;
namespace Application.Request.Document;
public class UploadDocumentFileRequest
{
    public IFormFile? File { get; set; }
}

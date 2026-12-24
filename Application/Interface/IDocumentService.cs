using Application.Request.Document;
using Application.Response;
namespace Application.Interface;
public interface IDocumentService
{
    Task<ApiResponse> GetAllAsync(DocumentQueryRequest request);
    Task<ApiResponse> GetByIdAsync(Guid id);
    Task<ApiResponse> CreateAsync(CreateDocumentRequest request);
    Task<ApiResponse> UpdateAsync(Guid id, UpdateDocumentRequest request);
    Task<ApiResponse> DeleteAsync(Guid id);
    Task<ApiResponse> UploadFileAsync(Guid id, UploadDocumentFileRequest request);
    Task<(Stream Content, string FileName)?> DownloadFileAsync(Guid id);
}

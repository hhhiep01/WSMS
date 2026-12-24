using Application.Request.Document;
using Domain.Entity;
namespace Application.Repository;
public interface IDocumentRepository : IGenericRepository<Document>
{
    Task<(List<Document> Items, int TotalCount)> GetPagedAsync(DocumentQueryRequest request);
    Task<Document?> GetByIdWithCreatorAsync(Guid id);
}

using Application.Repository;
using Application.Request.Document;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Repositories;
public class DocumentRepository : GenericRepository<Document>, IDocumentRepository
{
    public DocumentRepository(AppDbContext context) : base(context) { }

    public Task<(List<Document> Items, int TotalCount)> GetPagedAsync(DocumentQueryRequest request)
    {
        var keyword = request.Search?.Trim().ToLower();
        var query = _db.AsNoTracking().Include(x => x.CreatedByAccount)
            .Where(x => !x.IsDeleted
                && (!request.DateFrom.HasValue || x.DocumentDate >= request.DateFrom)
                && (!request.DateTo.HasValue || x.DocumentDate <= request.DateTo)
                && (string.IsNullOrEmpty(keyword) || x.DocumentName.ToLower().Contains(keyword)
                    || (x.DocumentNumber != null && x.DocumentNumber.ToLower().Contains(keyword))))
            .OrderByDescending(x => x.CreatedDate).ThenBy(x => x.Id);
        return ToPagedAsync(query, request.PageNumber, request.PageSize);
    }

    public Task<Document?> GetByIdWithCreatorAsync(Guid id) =>
        _db.AsNoTracking().Include(x => x.CreatedByAccount)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
}

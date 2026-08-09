using Application.Request.WorkTemplate;
using Domain.Entity;

namespace Application.Repository
{
    public interface IWorkTemplateRepository : IGenericRepository<WorkTemplate>
    {
        Task<(List<WorkTemplate> Items, int TotalCount)> GetPagedAsync(WorkTemplateQueryRequest request);
    }
}

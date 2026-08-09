using Application.Request.WorkCategory;
using Domain.Entity;

namespace Application.Repository
{
    public interface IWorkCategoryRepository : IGenericRepository<WorkCategory>
    {
        Task<(List<WorkCategory> Items, int TotalCount)> GetPagedAsync(WorkCategoryQueryRequest request);
    }
}

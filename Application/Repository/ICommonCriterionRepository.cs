using Application.Request.CommonCriterion;
using Domain.Entity;

namespace Application.Repository
{
    public interface ICommonCriterionRepository : IGenericRepository<CommonCriterion>
    {
        Task<(List<CommonCriterion> Items, int TotalCount)> GetPagedAsync(CommonCriterionQueryRequest request);
    }
}

using Application.Request.EvaluationPeriod;
using Domain.Entity;

namespace Application.Repository
{
    public interface IEvaluationPeriodRepository : IGenericRepository<EvaluationPeriod>
    {
        Task<(List<EvaluationPeriod> Items, int TotalCount)> GetPagedAsync(EvaluationPeriodQueryRequest request);
    }
}

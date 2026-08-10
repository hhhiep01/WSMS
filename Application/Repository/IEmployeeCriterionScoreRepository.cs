using Domain.Entity;

namespace Application.Repository
{
    public interface IEmployeeCriterionScoreRepository : IGenericRepository<EmployeeCriterionScore>
    {
        Task<List<EmployeeCriterionScore>> GetByPeriodUserAsync(Guid periodId, Guid userId);
    }
}

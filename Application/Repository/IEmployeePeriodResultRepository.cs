using Domain.Entity;

namespace Application.Repository
{
    public interface IEmployeePeriodResultRepository : IGenericRepository<EmployeePeriodResult>
    {
        Task<EmployeePeriodResult?> GetByPeriodUserAsync(Guid periodId, Guid userId);
    }
}

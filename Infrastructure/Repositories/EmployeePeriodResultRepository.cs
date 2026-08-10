using Application.Repository;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class EmployeePeriodResultRepository : GenericRepository<EmployeePeriodResult>, IEmployeePeriodResultRepository
    {
        public EmployeePeriodResultRepository(AppDbContext context) : base(context)
        {
        }

        public Task<EmployeePeriodResult?> GetByPeriodUserAsync(Guid periodId, Guid userId)
        {
            return _db.FirstOrDefaultAsync(x => x.PeriodId == periodId && x.UserId == userId);
        }
    }
}

using Application.Repository;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class EmployeeCriterionScoreRepository : GenericRepository<EmployeeCriterionScore>, IEmployeeCriterionScoreRepository
    {
        public EmployeeCriterionScoreRepository(AppDbContext context) : base(context)
        {
        }

        public Task<List<EmployeeCriterionScore>> GetByPeriodUserAsync(Guid periodId, Guid userId)
        {
            return _db
                .Where(x => x.PeriodId == periodId && x.UserId == userId)
                .Include(x => x.Criterion)
                .ToListAsync();
        }
    }
}

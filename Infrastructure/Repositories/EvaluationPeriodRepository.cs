using Application.Repository;
using Domain.Entity;

namespace Infrastructure.Repositories
{
    public class EvaluationPeriodRepository : GenericRepository<EvaluationPeriod>, IEvaluationPeriodRepository
    {
        public EvaluationPeriodRepository(AppDbContext context) : base(context)
        {
        }
    }
}

using Application.Repository;
using Domain.Entity;

namespace Infrastructure.Repositories
{
    public class WorkTaskRepository : GenericRepository<WorkTask>, IWorkTaskRepository
    {
        public WorkTaskRepository(AppDbContext context) : base(context)
        {
        }
    }
}

using Application.Repository;
using Domain.Entity;

namespace Infrastructure.Repositories
{
    public class WorkCategoryRepository : GenericRepository<WorkCategory>, IWorkCategoryRepository
    {
        public WorkCategoryRepository(AppDbContext context) : base(context)
        {
        }
    }
}

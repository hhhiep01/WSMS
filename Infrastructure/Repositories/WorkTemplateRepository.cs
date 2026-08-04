using Application.Repository;
using Domain.Entity;

namespace Infrastructure.Repositories
{
    public class WorkTemplateRepository : GenericRepository<WorkTemplate>, IWorkTemplateRepository
    {
        public WorkTemplateRepository(AppDbContext context) : base(context)
        {
        }
    }
}

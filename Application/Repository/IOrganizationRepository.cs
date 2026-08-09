using Application.Request.Organization;
using Domain.Entity;

namespace Application.Repository
{
    public interface IOrganizationRepository : IGenericRepository<Organization>
    {
        Task<(List<Organization> Items, int TotalCount)> GetPagedAsync(OrganizationQueryRequest request);
    }
}

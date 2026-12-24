using Application.Request.ComponentType;
using Domain.Entity;

namespace Application.Repository;

public interface IComponentTypeRepository : IGenericRepository<ComponentType>
{
    Task<(List<ComponentType> Items, int TotalCount)> GetPagedAsync(
        ComponentTypeQueryRequest request);
}

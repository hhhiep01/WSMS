using Application.Repository;
using Application.Request.ComponentType;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ComponentTypeRepository :
    GenericRepository<ComponentType>, IComponentTypeRepository
{
    public ComponentTypeRepository(AppDbContext context) : base(context)
    {
    }

    public Task<(List<ComponentType> Items, int TotalCount)> GetPagedAsync(
        ComponentTypeQueryRequest request)
    {
        var search = request.Search?.Trim().ToLower();
        var componentGroup = request.ComponentGroup?.Trim().ToLower();
        var query = _db.AsNoTracking()
            .Where(x => !x.IsDeleted
                && (!request.IsActive.HasValue || x.IsActive == request.IsActive)
                && (string.IsNullOrEmpty(componentGroup)
                    || (x.ComponentGroup != null
                        && x.ComponentGroup.ToLower() == componentGroup))
                && (string.IsNullOrEmpty(search)
                    || (x.ComponentGroup != null
                        && x.ComponentGroup.ToLower().Contains(search))
                    || x.ComponentName.ToLower().Contains(search)
                    || (x.Specification != null
                        && x.Specification.ToLower().Contains(search))))
            .OrderBy(x => x.ComponentName)
            .ThenBy(x => x.Specification)
            .ThenBy(x => x.Id);

        return ToPagedAsync(query, request.PageNumber, request.PageSize);
    }
}

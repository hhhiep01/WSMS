using Application.Repository;
using Application.Request.Route;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class RouteRepository : GenericRepository<Route>, IRouteRepository
{
    public RouteRepository(AppDbContext context) : base(context)
    {
    }

    public Task<(List<Route> Items, int TotalCount)> GetPagedAsync(RouteQueryRequest request)
    {
        var search = request.Search?.Trim().ToLower();
        var query = _db.AsNoTracking()
            .Where(x => !x.IsDeleted
                && (!request.IsActive.HasValue || x.IsActive == request.IsActive)
                && (string.IsNullOrEmpty(search)
                    || x.RouteCode.ToLower().Contains(search)
                    || x.RouteName.ToLower().Contains(search)))
            .OrderBy(x => x.RouteName)
            .ThenBy(x => x.Id);

        return ToPagedAsync(query, request.PageNumber, request.PageSize);
    }
}

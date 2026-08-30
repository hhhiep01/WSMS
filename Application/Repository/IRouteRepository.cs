using Application.Request.Route;
using Domain.Entity;

namespace Application.Repository;

public interface IRouteRepository : IGenericRepository<Route>
{
    Task<(List<Route> Items, int TotalCount)> GetPagedAsync(RouteQueryRequest request);
}

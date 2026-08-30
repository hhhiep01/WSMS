using Application.Request.Route;
using Application.Response;

namespace Application.Interface;

public interface IRouteService
{
    Task<ApiResponse> GetAllAsync(RouteQueryRequest request);
    Task<ApiResponse> GetByIdAsync(Guid id);
    Task<ApiResponse> CreateAsync(CreateRouteRequest request);
    Task<ApiResponse> UpdateAsync(Guid id, UpdateRouteRequest request);
    Task<ApiResponse> DeleteAsync(Guid id);
}

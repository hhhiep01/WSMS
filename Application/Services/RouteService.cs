using Application.Common;
using Application.Interface;
using Application.Request.Route;
using Application.Response;
using Application.Response.Route;
using AutoMapper;
using Domain.Entity;

namespace Application.Services;

public class RouteService : IRouteService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public RouteService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<ApiResponse> GetAllAsync(RouteQueryRequest request)
    {
        var response = new ApiResponse();
        var (routes, totalCount) = await _unitOfWork.Routes.GetPagedAsync(request);
        var items = _mapper.Map<IEnumerable<RouteResponse>>(routes);

        return response.SetOk(new PagedResult<RouteResponse>(
            items, totalCount, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByIdAsync(Guid id)
    {
        var response = new ApiResponse();
        var route = await _unitOfWork.Routes.GetAsync(x => x.Id == id && !x.IsDeleted);

        return route == null
            ? response.SetNotFound(message: "Route not found")
            : response.SetOk(_mapper.Map<RouteResponse>(route));
    }

    public async Task<ApiResponse> CreateAsync(CreateRouteRequest request)
    {
        var response = new ApiResponse();
        var routeCode = request.RouteCode.Trim();
        var existingRoute = await _unitOfWork.Routes.GetAsync(x => x.RouteCode == routeCode);
        if (existingRoute != null)
        {
            return response.SetBadRequest(message: "Route code already exists");
        }

        var route = _mapper.Map<Route>(request);
        await _unitOfWork.Routes.AddAsync(route);
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Create route successfully");
    }

    public async Task<ApiResponse> UpdateAsync(Guid id, UpdateRouteRequest request)
    {
        var response = new ApiResponse();
        var route = await _unitOfWork.Routes.GetAsync(x => x.Id == id && !x.IsDeleted);
        if (route == null)
        {
            return response.SetNotFound(message: "Route not found");
        }

        var routeCode = request.RouteCode.Trim();
        var existingRoute = await _unitOfWork.Routes.GetAsync(
            x => x.RouteCode == routeCode && x.Id != id);
        if (existingRoute != null)
        {
            return response.SetBadRequest(message: "Route code already exists");
        }

        _mapper.Map(request, route);
        route.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Update route successfully");
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        var response = new ApiResponse();
        var route = await _unitOfWork.Routes.GetAsync(x => x.Id == id && !x.IsDeleted);
        if (route == null)
        {
            return response.SetNotFound(message: "Route not found");
        }

        route.IsActive = false;
        route.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Deactivate route successfully");
    }
}

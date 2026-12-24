using Application.Common;
using Application.Interface;
using Application.Request.ComponentType;
using Application.Response;
using Application.Response.ComponentType;
using AutoMapper;
using Domain.Entity;

namespace Application.Services;

public class ComponentTypeService : IComponentTypeService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public ComponentTypeService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<ApiResponse> GetAllAsync(ComponentTypeQueryRequest request)
    {
        var response = new ApiResponse();
        var (componentTypes, totalCount) =
            await _unitOfWork.ComponentTypes.GetPagedAsync(request);
        var items = _mapper.Map<IEnumerable<ComponentTypeResponse>>(componentTypes);

        return response.SetOk(new PagedResult<ComponentTypeResponse>(
            items, totalCount, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByIdAsync(Guid id)
    {
        var response = new ApiResponse();
        var componentType = await _unitOfWork.ComponentTypes.GetAsync(
            x => x.Id == id && !x.IsDeleted);

        return componentType == null
            ? response.SetNotFound(message: "Component type not found")
            : response.SetOk(_mapper.Map<ComponentTypeResponse>(componentType));
    }

    public async Task<ApiResponse> CreateAsync(CreateComponentTypeRequest request)
    {
        var response = new ApiResponse();
        if (string.IsNullOrWhiteSpace(request.ComponentName))
        {
            return response.SetBadRequest(message: "Component type name is required");
        }

        var componentName = request.ComponentName.Trim();
        var specification = NormalizeOptional(request.Specification);
        var existingComponentType = await _unitOfWork.ComponentTypes.GetAsync(
            x => x.ComponentName == componentName
                && x.Specification == specification);
        if (existingComponentType != null)
        {
            return response.SetBadRequest(
                message: "Component type name and specification already exist");
        }

        var componentType = _mapper.Map<ComponentType>(request);
        await _unitOfWork.ComponentTypes.AddAsync(componentType);
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Create component type successfully");
    }

    public async Task<ApiResponse> UpdateAsync(
        Guid id,
        UpdateComponentTypeRequest request)
    {
        var response = new ApiResponse();
        var componentType = await _unitOfWork.ComponentTypes.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (componentType == null)
        {
            return response.SetNotFound(message: "Component type not found");
        }

        if (string.IsNullOrWhiteSpace(request.ComponentName))
        {
            return response.SetBadRequest(message: "Component type name is required");
        }

        var componentName = request.ComponentName.Trim();
        var specification = NormalizeOptional(request.Specification);
        var existingComponentType = await _unitOfWork.ComponentTypes.GetAsync(
            x => x.ComponentName == componentName
                && x.Specification == specification
                && x.Id != id);
        if (existingComponentType != null)
        {
            return response.SetBadRequest(
                message: "Component type name and specification already exist");
        }

        _mapper.Map(request, componentType);
        componentType.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Update component type successfully");
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        var response = new ApiResponse();
        var componentType = await _unitOfWork.ComponentTypes.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (componentType == null)
        {
            return response.SetNotFound(message: "Component type not found");
        }

        componentType.IsActive = false;
        componentType.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Deactivate component type successfully");
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

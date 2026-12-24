using Application.Common;
using Application.Interface;
using Application.Request.AssetComponent;
using Application.Response;
using Application.Response.AssetComponent;
using AutoMapper;
using Domain.Entity;

namespace Application.Services;

public class AssetComponentService : IAssetComponentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public AssetComponentService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<ApiResponse> GetAllAsync(AssetComponentQueryRequest request)
    {
        var response = new ApiResponse();
        var (assetComponents, totalCount) =
            await _unitOfWork.AssetComponents.GetPagedAsync(request);
        var items = _mapper.Map<IEnumerable<AssetComponentResponse>>(assetComponents);

        return response.SetOk(new PagedResult<AssetComponentResponse>(
            items, totalCount, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByIdAsync(Guid id)
    {
        var response = new ApiResponse();
        var assetComponent =
            await _unitOfWork.AssetComponents.GetByIdWithDetailsAsync(id);

        return assetComponent == null
            ? response.SetNotFound(message: "Asset component not found")
            : response.SetOk(_mapper.Map<AssetComponentResponse>(assetComponent));
    }

    public async Task<ApiResponse> CreateAsync(CreateAssetComponentRequest request)
    {
        var response = new ApiResponse();
        if (request.AssetId == Guid.Empty)
        {
            return response.SetBadRequest(message: "AssetId is required");
        }

        if (request.ComponentTypeId == Guid.Empty)
        {
            return response.SetBadRequest(message: "ComponentTypeId is required");
        }

        if (request.Quantity <= 0)
        {
            return response.SetBadRequest(message: "Quantity must be greater than zero");
        }

        var relationshipError = await ValidateRelationshipsAsync(
            request.AssetId, request.ComponentTypeId);
        if (relationshipError != null)
        {
            return response.SetBadRequest(message: relationshipError);
        }

        var existingAssetComponent = await _unitOfWork.AssetComponents.GetAsync(
            x => x.AssetId == request.AssetId
                && x.ComponentTypeId == request.ComponentTypeId);
        if (existingAssetComponent != null)
        {
            return response.SetBadRequest(
                message: "Asset component already exists");
        }

        var assetComponent = _mapper.Map<AssetComponent>(request);
        await _unitOfWork.AssetComponents.AddAsync(assetComponent);
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Create asset component successfully");
    }

    public async Task<ApiResponse> UpdateAsync(
        Guid id,
        UpdateAssetComponentRequest request)
    {
        var response = new ApiResponse();
        var assetComponent = await _unitOfWork.AssetComponents.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (assetComponent == null)
        {
            return response.SetNotFound(message: "Asset component not found");
        }

        if (request.AssetId == Guid.Empty)
        {
            return response.SetBadRequest(message: "AssetId is required");
        }

        if (request.ComponentTypeId == Guid.Empty)
        {
            return response.SetBadRequest(message: "ComponentTypeId is required");
        }

        if (request.Quantity <= 0)
        {
            return response.SetBadRequest(message: "Quantity must be greater than zero");
        }

        var relationshipError = await ValidateRelationshipsAsync(
            request.AssetId, request.ComponentTypeId);
        if (relationshipError != null)
        {
            return response.SetBadRequest(message: relationshipError);
        }

        var existingAssetComponent = await _unitOfWork.AssetComponents.GetAsync(
            x => x.AssetId == request.AssetId
                && x.ComponentTypeId == request.ComponentTypeId
                && x.Id != id);
        if (existingAssetComponent != null)
        {
            return response.SetBadRequest(
                message: "Asset component already exists");
        }

        _mapper.Map(request, assetComponent);
        assetComponent.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Update asset component successfully");
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        var response = new ApiResponse();
        var assetComponent = await _unitOfWork.AssetComponents.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (assetComponent == null)
        {
            return response.SetNotFound(message: "Asset component not found");
        }

        await _unitOfWork.AssetComponents.RemoveByIdAsync(id);
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Delete asset component successfully");
    }

    private async Task<string?> ValidateRelationshipsAsync(
        Guid assetId,
        Guid componentTypeId)
    {
        var asset = await _unitOfWork.Assets.GetAsync(
            x => x.Id == assetId && !x.IsDeleted);
        if (asset == null)
        {
            return "Asset not found";
        }

        var componentType = await _unitOfWork.ComponentTypes.GetAsync(
            x => x.Id == componentTypeId && !x.IsDeleted);
        return componentType == null ? "Component type not found" : null;
    }
}

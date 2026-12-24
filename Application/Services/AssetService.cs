using Application.Common;
using Application.Interface;
using Application.Request.Asset;
using Application.Response;
using Application.Response.Asset;
using AutoMapper;
using Domain.Entity;

namespace Application.Services;

public class AssetService : IAssetService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public AssetService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<ApiResponse> GetAllAsync(AssetQueryRequest request)
    {
        var response = new ApiResponse();
        var (assets, totalCount) = await _unitOfWork.Assets.GetPagedAsync(request);
        var items = _mapper.Map<IEnumerable<AssetResponse>>(assets);

        return response.SetOk(new PagedResult<AssetResponse>(
            items, totalCount, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByIdAsync(Guid id)
    {
        var response = new ApiResponse();
        var asset = await _unitOfWork.Assets.GetByIdWithDetailsAsync(id);

        return asset == null
            ? response.SetNotFound(message: "Asset not found")
            : response.SetOk(_mapper.Map<AssetResponse>(asset));
    }

    public async Task<ApiResponse> CreateAsync(CreateAssetRequest request)
    {
        var response = new ApiResponse();
        if (request.RouteId == Guid.Empty)
        {
            return response.SetBadRequest(message: "RouteId is required");
        }

        if (string.IsNullOrWhiteSpace(request.AssetName))
        {
            return response.SetBadRequest(message: "Asset name is required");
        }

        var relationshipError = await ValidateRelationshipsAsync(
            request.RouteId, request.AssetTypeId);
        if (relationshipError != null)
        {
            return response.SetBadRequest(message: relationshipError);
        }

        var asset = _mapper.Map<Asset>(request);
        await _unitOfWork.Assets.AddAsync(asset);
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Create asset successfully");
    }

    public async Task<ApiResponse> UpdateAsync(Guid id, UpdateAssetRequest request)
    {
        var response = new ApiResponse();
        var asset = await _unitOfWork.Assets.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (asset == null)
        {
            return response.SetNotFound(message: "Asset not found");
        }

        if (request.RouteId == Guid.Empty)
        {
            return response.SetBadRequest(message: "RouteId is required");
        }

        if (string.IsNullOrWhiteSpace(request.AssetName))
        {
            return response.SetBadRequest(message: "Asset name is required");
        }

        var relationshipError = await ValidateRelationshipsAsync(
            request.RouteId, request.AssetTypeId);
        if (relationshipError != null)
        {
            return response.SetBadRequest(message: relationshipError);
        }

        _mapper.Map(request, asset);
        asset.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Update asset successfully");
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        var response = new ApiResponse();
        var asset = await _unitOfWork.Assets.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (asset == null)
        {
            return response.SetNotFound(message: "Asset not found");
        }

        asset.IsActive = false;
        asset.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Deactivate asset successfully");
    }

    private async Task<string?> ValidateRelationshipsAsync(
        Guid routeId,
        Guid? assetTypeId)
    {
        var route = await _unitOfWork.Routes.GetAsync(
            x => x.Id == routeId && !x.IsDeleted);
        if (route == null)
        {
            return "Route not found";
        }

        if (assetTypeId.HasValue)
        {
            var assetType = await _unitOfWork.AssetTypes.GetAsync(
                x => x.Id == assetTypeId.Value && !x.IsDeleted);
            if (assetType == null)
            {
                return "Asset type not found";
            }
        }

        return null;
    }
}

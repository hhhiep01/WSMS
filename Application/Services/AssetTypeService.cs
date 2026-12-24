using Application.Common;
using Application.Interface;
using Application.Request.AssetType;
using Application.Response;
using Application.Response.AssetType;
using AutoMapper;
using Domain.Entity;

namespace Application.Services;

public class AssetTypeService : IAssetTypeService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public AssetTypeService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<ApiResponse> GetAllAsync(AssetTypeQueryRequest request)
    {
        var response = new ApiResponse();
        var (assetTypes, totalCount) =
            await _unitOfWork.AssetTypes.GetPagedAsync(request);
        var items = _mapper.Map<IEnumerable<AssetTypeResponse>>(assetTypes);

        return response.SetOk(new PagedResult<AssetTypeResponse>(
            items, totalCount, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByIdAsync(Guid id)
    {
        var response = new ApiResponse();
        var assetType = await _unitOfWork.AssetTypes.GetAsync(
            x => x.Id == id && !x.IsDeleted);

        return assetType == null
            ? response.SetNotFound(message: "Asset type not found")
            : response.SetOk(_mapper.Map<AssetTypeResponse>(assetType));
    }

    public async Task<ApiResponse> CreateAsync(CreateAssetTypeRequest request)
    {
        var response = new ApiResponse();
        if (string.IsNullOrWhiteSpace(request.TypeName))
        {
            return response.SetBadRequest(message: "Asset type name is required");
        }

        var typeCode = NormalizeTypeCode(request.TypeCode);
        if (typeCode != null)
        {
            var existingAssetType = await _unitOfWork.AssetTypes.GetAsync(
                x => x.TypeCode == typeCode);
            if (existingAssetType != null)
            {
                return response.SetBadRequest(message: "Asset type code already exists");
            }
        }

        var assetType = _mapper.Map<AssetType>(request);
        await _unitOfWork.AssetTypes.AddAsync(assetType);
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Create asset type successfully");
    }

    public async Task<ApiResponse> UpdateAsync(
        Guid id,
        UpdateAssetTypeRequest request)
    {
        var response = new ApiResponse();
        var assetType = await _unitOfWork.AssetTypes.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (assetType == null)
        {
            return response.SetNotFound(message: "Asset type not found");
        }

        if (string.IsNullOrWhiteSpace(request.TypeName))
        {
            return response.SetBadRequest(message: "Asset type name is required");
        }

        var typeCode = NormalizeTypeCode(request.TypeCode);
        if (typeCode != null)
        {
            var existingAssetType = await _unitOfWork.AssetTypes.GetAsync(
                x => x.TypeCode == typeCode && x.Id != id);
            if (existingAssetType != null)
            {
                return response.SetBadRequest(message: "Asset type code already exists");
            }
        }

        _mapper.Map(request, assetType);
        assetType.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Update asset type successfully");
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        var response = new ApiResponse();
        var assetType = await _unitOfWork.AssetTypes.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (assetType == null)
        {
            return response.SetNotFound(message: "Asset type not found");
        }

        assetType.IsActive = false;
        assetType.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Deactivate asset type successfully");
    }

    private static string? NormalizeTypeCode(string? typeCode)
    {
        return string.IsNullOrWhiteSpace(typeCode) ? null : typeCode.Trim();
    }
}

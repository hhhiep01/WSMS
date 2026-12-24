using Application.Common;
using Application.Interface;
using Application.Request.RepairAction;
using Application.Response;
using Application.Response.RepairAction;
using AutoMapper;
using Domain.Entity;

namespace Application.Services;

public class RepairActionService : IRepairActionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public RepairActionService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<ApiResponse> GetAllAsync(RepairActionQueryRequest request)
    {
        var response = new ApiResponse();
        var (repairActions, totalCount) =
            await _unitOfWork.RepairActions.GetPagedAsync(request);
        var items = _mapper.Map<IEnumerable<RepairActionResponse>>(repairActions);

        return response.SetOk(new PagedResult<RepairActionResponse>(
            items, totalCount, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByIdAsync(Guid id)
    {
        var response = new ApiResponse();
        var repairAction = await _unitOfWork.RepairActions
            .GetByIdWithAssetTypeAsync(id);

        return repairAction == null
            ? response.SetNotFound(message: "Repair action not found")
            : response.SetOk(_mapper.Map<RepairActionResponse>(repairAction));
    }

    public async Task<ApiResponse> CreateAsync(CreateRepairActionRequest request)
    {
        var response = new ApiResponse();
        if (string.IsNullOrWhiteSpace(request.ActionName))
        {
            return response.SetBadRequest(message: "Repair action name is required");
        }

        var relationshipError = await ValidateAssetTypeAsync(request.AssetTypeId);
        if (relationshipError != null)
        {
            return response.SetBadRequest(message: relationshipError);
        }

        var actionCode = NormalizeOptional(request.ActionCode);
        if (actionCode != null
            && await _unitOfWork.RepairActions.ExistsByActionCodeAsync(actionCode))
        {
            return response.SetBadRequest(message: "Repair action code already exists");
        }

        var repairAction = _mapper.Map<RepairAction>(request);
        await _unitOfWork.RepairActions.AddAsync(repairAction);
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Create repair action successfully");
    }

    public async Task<ApiResponse> UpdateAsync(
        Guid id,
        UpdateRepairActionRequest request)
    {
        var response = new ApiResponse();
        var repairAction = await _unitOfWork.RepairActions.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (repairAction == null)
        {
            return response.SetNotFound(message: "Repair action not found");
        }

        if (string.IsNullOrWhiteSpace(request.ActionName))
        {
            return response.SetBadRequest(message: "Repair action name is required");
        }

        var relationshipError = await ValidateAssetTypeAsync(request.AssetTypeId);
        if (relationshipError != null)
        {
            return response.SetBadRequest(message: relationshipError);
        }

        var actionCode = NormalizeOptional(request.ActionCode);
        if (actionCode != null
            && await _unitOfWork.RepairActions.ExistsByActionCodeAsync(
                actionCode,
                id))
        {
            return response.SetBadRequest(message: "Repair action code already exists");
        }

        _mapper.Map(request, repairAction);
        repairAction.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Update repair action successfully");
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        var response = new ApiResponse();
        var repairAction = await _unitOfWork.RepairActions.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (repairAction == null)
        {
            return response.SetNotFound(message: "Repair action not found");
        }

        repairAction.IsActive = false;
        repairAction.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Deactivate repair action successfully");
    }

    private async Task<string?> ValidateAssetTypeAsync(Guid? assetTypeId)
    {
        if (!assetTypeId.HasValue)
        {
            return null;
        }

        var assetType = await _unitOfWork.AssetTypes.GetAsync(
            x => x.Id == assetTypeId.Value && !x.IsDeleted);
        return assetType == null ? "Asset type not found" : null;
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

using Application.Common;
using Application.Interface;
using Application.Request.PriceItem;
using Application.Response;
using Application.Response.PriceItem;
using AutoMapper;
using Domain.Entity;

namespace Application.Services;

public class PriceItemService : IPriceItemService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public PriceItemService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<ApiResponse> GetAllAsync(PriceItemQueryRequest request)
    {
        var response = new ApiResponse();
        var (priceItems, totalCount) =
            await _unitOfWork.PriceItems.GetPagedAsync(request);
        var items = _mapper.Map<IEnumerable<PriceItemResponse>>(priceItems);

        return response.SetOk(new PagedResult<PriceItemResponse>(
            items, totalCount, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByIdAsync(Guid id)
    {
        var response = new ApiResponse();
        var priceItem = await _unitOfWork.PriceItems
            .GetByIdWithRepairActionAsync(id);

        return priceItem == null
            ? response.SetNotFound(message: "Price item not found")
            : response.SetOk(_mapper.Map<PriceItemResponse>(priceItem));
    }

    public async Task<ApiResponse> CreateAsync(CreatePriceItemRequest request)
    {
        var response = new ApiResponse();
        var validationError = ValidateRequest(
            request.RepairActionId,
            request.Year,
            request.Unit,
            request.UnitPrice);
        if (validationError != null)
        {
            return response.SetBadRequest(message: validationError);
        }

        var relationshipError = await ValidateRepairActionAsync(
            request.RepairActionId);
        if (relationshipError != null)
        {
            return response.SetBadRequest(message: relationshipError);
        }

        if (await _unitOfWork.PriceItems.ExistsByRepairActionAndYearAsync(
            request.RepairActionId,
            request.Year))
        {
            return response.SetBadRequest(
                message: "A price item for this repair action and year already exists");
        }

        var priceItem = _mapper.Map<PriceItem>(request);
        await _unitOfWork.PriceItems.AddAsync(priceItem);
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Create price item successfully");
    }

    public async Task<ApiResponse> UpdateAsync(
        Guid id,
        UpdatePriceItemRequest request)
    {
        var response = new ApiResponse();
        var priceItem = await _unitOfWork.PriceItems.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (priceItem == null)
        {
            return response.SetNotFound(message: "Price item not found");
        }

        var validationError = ValidateRequest(
            request.RepairActionId,
            request.Year,
            request.Unit,
            request.UnitPrice);
        if (validationError != null)
        {
            return response.SetBadRequest(message: validationError);
        }

        var relationshipError = await ValidateRepairActionAsync(
            request.RepairActionId);
        if (relationshipError != null)
        {
            return response.SetBadRequest(message: relationshipError);
        }

        if (await _unitOfWork.PriceItems.ExistsByRepairActionAndYearAsync(
            request.RepairActionId,
            request.Year,
            id))
        {
            return response.SetBadRequest(
                message: "A price item for this repair action and year already exists");
        }

        _mapper.Map(request, priceItem);
        priceItem.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Update price item successfully");
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        var response = new ApiResponse();
        var priceItem = await _unitOfWork.PriceItems.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (priceItem == null)
        {
            return response.SetNotFound(message: "Price item not found");
        }

        await _unitOfWork.PriceItems.RemoveByIdAsync(id);
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Delete price item successfully");
    }

    private async Task<string?> ValidateRepairActionAsync(Guid repairActionId)
    {
        var repairAction = await _unitOfWork.RepairActions.GetAsync(
            x => x.Id == repairActionId && !x.IsDeleted);
        return repairAction == null ? "Repair action not found" : null;
    }

    private static string? ValidateRequest(
        Guid repairActionId,
        int year,
        string unit,
        decimal? unitPrice)
    {
        if (repairActionId == Guid.Empty)
        {
            return "RepairActionId is required";
        }

        if (year is < 1 or > 9999)
        {
            return "Year must be between 1 and 9999";
        }

        if (string.IsNullOrWhiteSpace(unit))
        {
            return "Unit is required";
        }

        if (!unitPrice.HasValue)
        {
            return "Unit price is required";
        }

        return unitPrice.Value < 0
            ? "Unit price must be greater than or equal to zero"
            : null;
    }
}

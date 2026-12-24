using Application.Common;
using Application.Interface;
using Application.Request.MaintenancePeriod;
using Application.Response;
using Application.Response.MaintenancePeriod;
using AutoMapper;
using Domain.Entity;

namespace Application.Services;

public class MaintenancePeriodService : IMaintenancePeriodService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IClaimService _claimService;

    public MaintenancePeriodService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IClaimService claimService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _claimService = claimService;
    }

    public async Task<ApiResponse> GetAllAsync(MaintenancePeriodQueryRequest request)
    {
        var response = new ApiResponse();
        var (periods, totalCount) =
            await _unitOfWork.MaintenancePeriods.GetPagedAsync(request);
        var items = _mapper.Map<IEnumerable<MaintenancePeriodResponse>>(periods);

        return response.SetOk(new PagedResult<MaintenancePeriodResponse>(
            items, totalCount, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByIdAsync(Guid id)
    {
        var response = new ApiResponse();
        var period = await _unitOfWork.MaintenancePeriods
            .GetByIdWithCreatorAsync(id);

        return period == null
            ? response.SetNotFound(message: "Maintenance period not found")
            : response.SetOk(_mapper.Map<MaintenancePeriodResponse>(period));
    }

    public async Task<ApiResponse> CreateAsync(CreateMaintenancePeriodRequest request)
    {
        var response = new ApiResponse();
        var validationError = ValidatePeriod(request.Year, request.Quarter);
        if (validationError != null)
        {
            return response.SetBadRequest(message: validationError);
        }

        if (await _unitOfWork.MaintenancePeriods.ExistsByYearAndQuarterAsync(
            request.Year,
            request.Quarter))
        {
            return response.SetBadRequest(
                message: "A maintenance period for this year and quarter already exists");
        }

        var period = _mapper.Map<MaintenancePeriod>(request);
        period.Status = MaintenancePeriodStatuses.Open;
        period.CreatedBy = _claimService.GetUserClaim().Id;

        await _unitOfWork.MaintenancePeriods.AddAsync(period);
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk(new { period.Id });
    }

    public async Task<ApiResponse> UpdateAsync(
        Guid id,
        UpdateMaintenancePeriodRequest request)
    {
        var response = new ApiResponse();
        var validationError = ValidatePeriod(request.Year, request.Quarter);
        if (validationError != null)
        {
            return response.SetBadRequest(message: validationError);
        }

        var period = await _unitOfWork.MaintenancePeriods.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (period == null)
        {
            return response.SetNotFound(message: "Maintenance period not found");
        }

        if (await _unitOfWork.MaintenancePeriods.ExistsByYearAndQuarterAsync(
            request.Year,
            request.Quarter,
            id))
        {
            return response.SetBadRequest(
                message: "A maintenance period for this year and quarter already exists");
        }

        _mapper.Map(request, period);
        period.ModifiedBy = _claimService.GetUserClaim().Id;
        period.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Update maintenance period successfully");
    }

    public async Task<ApiResponse> ChangeStatusAsync(
        Guid id,
        ChangeMaintenancePeriodStatusRequest request)
    {
        var response = new ApiResponse();
        if (!MaintenancePeriodStatuses.IsSupported(request.Status))
        {
            return response.SetBadRequest(message: "Status must be OPEN or LOCKED");
        }

        var period = await _unitOfWork.MaintenancePeriods.GetAsync(
            x => x.Id == id && !x.IsDeleted);
        if (period == null)
        {
            return response.SetNotFound(message: "Maintenance period not found");
        }

        period.Status = request.Status.Trim().ToUpperInvariant();
        period.ModifiedBy = _claimService.GetUserClaim().Id;
        period.ModifiedDate = VietnamTime.Now;
        await _unitOfWork.SaveChangeAsync();

        return response.SetOk("Change maintenance period status successfully");
    }

    private static string? ValidatePeriod(int year, int quarter)
    {
        if (year is < 1 or > 9999)
        {
            return "Year must be between 1 and 9999";
        }

        return quarter is < 1 or > 4
            ? "Quarter must be between 1 and 4"
            : null;
    }
}

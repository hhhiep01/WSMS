using Application.Common;
using Application.Interface;
using Application.Request.RepairRecord;
using Application.Response;
using Application.Response.RepairRecord;
using AutoMapper;
using Domain.Entity;
using Microsoft.AspNetCore.Http;
namespace Application.Services;

public class RepairRecordService : IRepairRecordService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly IClaimService _claims;
    private readonly IHttpContextAccessor _http;

    public RepairRecordService(IUnitOfWork uow, IMapper mapper, IClaimService claims, IHttpContextAccessor http)
    {
        _uow = uow;
        _mapper = mapper;
        _claims = claims;
        _http = http;
    }

    // Use the authenticated principal's role mapping, not client input or an unmapped "Role" claim.
    private Guid? OwnerId => _http.HttpContext?.User.IsInRole("ADMIN") == true
        ? null : _claims.GetUserClaim().Id;

    public async Task<ApiResponse> GetAllAsync(RepairRecordQueryRequest request)
    {
        var (items, total) = await _uow.RepairRecords.GetPagedAsync(request, OwnerId);
        return new ApiResponse().SetOk(new PagedResult<RepairRecordResponse>(
            _mapper.Map<IEnumerable<RepairRecordResponse>>(items), total, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByIdAsync(Guid id)
    {
        var record = await _uow.RepairRecords.GetByIdWithDetailsAsync(id, OwnerId);
        return record == null ? Missing() : new ApiResponse().SetOk(_mapper.Map<RepairRecordResponse>(record));
    }

    public async Task<ApiResponse> CreateAsync(CreateRepairRecordRequest request)
    {
        var response = new ApiResponse();
        await _uow.ExecuteInTransactionAsync(async () =>
        {
            var record = _mapper.Map<RepairRecord>(request);
            var error = await ValidateAndPriceAsync(record);
            if (error != null) { response.SetBadRequest(message: error); return; }
            record.CreatedBy = _claims.GetUserClaim().Id;
            await _uow.RepairRecords.AddAsync(record);
            await _uow.SaveChangeAsync();
            response.SetOk(new { record.Id });
        });
        return response;
    }

    public async Task<ApiResponse> UpdateAsync(Guid id, UpdateRepairRecordRequest request)
    {
        var response = new ApiResponse();
        await _uow.ExecuteInTransactionAsync(async () =>
        {
            var record = await _uow.RepairRecords.GetForUpdateAsync(id, OwnerId);
            if (record == null) { response = Missing(); return; }
            // Lock source and target periods in stable order, including when moving records.
            var periods = new Dictionary<Guid, MaintenancePeriod?>();
            foreach (var periodId in new[] { record.PeriodId, request.PeriodId }.Distinct().OrderBy(x => x))
                periods[periodId] = await _uow.RepairRecords.LockPeriodAsync(periodId);
            if (periods.Values.Any(x => x == null))
            { response.SetBadRequest(message: "Maintenance period not found"); return; }
            if (periods.Values.Any(x => x!.Status != MaintenancePeriodStatuses.Open))
            { response.SetBadRequest(message: "Maintenance period must be OPEN"); return; }

            _mapper.Map(request, record);
            var error = await ValidateAndPriceAsync(record, periods[request.PeriodId]);
            if (error != null) { response.SetBadRequest(message: error); return; }
            record.ModifiedBy = _claims.GetUserClaim().Id;
            record.ModifiedDate = VietnamTime.Now;
            await _uow.SaveChangeAsync();
            response.SetOk("Update repair record successfully");
        });
        return response;
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        var response = new ApiResponse();
        await _uow.ExecuteInTransactionAsync(async () =>
        {
            var record = await _uow.RepairRecords.GetForUpdateAsync(id, OwnerId);
            if (record == null) { response = Missing(); return; }
            var period = await _uow.RepairRecords.LockPeriodAsync(record.PeriodId);
            if (period == null || period.Status != MaintenancePeriodStatuses.Open)
            { response.SetBadRequest(message: "Maintenance period must be OPEN"); return; }
            await _uow.RepairRecords.RemoveByIdAsync(id);
            await _uow.SaveChangeAsync();
            response.SetOk("Delete repair record successfully");
        });
        return response;
    }

    private async Task<string?> ValidateAndPriceAsync(RepairRecord record, MaintenancePeriod? lockedPeriod = null)
    {
        if (record.Quantity <= 0 || record.Quantity > 999999999999999.999m
            || decimal.Round(record.Quantity, 3) != record.Quantity)
            return "Quantity must be positive and fit numeric(18,3)";

        var period = lockedPeriod ?? await _uow.RepairRecords.LockPeriodAsync(record.PeriodId);
        if (period == null) return "Maintenance period not found";
        if (period.Status != MaintenancePeriodStatuses.Open) return "Maintenance period must be OPEN";

        if (record.DamageCauseId.HasValue)
        {
            var cause = await _uow.DamageCauses.LockForSelectionAsync(record.DamageCauseId.Value);
            if (cause == null) return "Damage cause not found";
            if (!cause.IsActive) return "Damage cause is inactive";
            record.Cause = cause.CauseName;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(record.Cause)) return "Select a damage cause or provide custom Cause text";
            record.Cause = record.Cause.Trim();
        }

        var asset = await _uow.Assets.GetAsync(x => x.Id == record.AssetId && !x.IsDeleted);
        if (asset == null) return "Asset not found";
        if (!asset.IsActive) return "Asset is inactive";
        var action = await _uow.RepairActions.GetAsync(x => x.Id == record.RepairActionId && !x.IsDeleted);
        if (action == null) return "Repair action not found";
        if (!action.IsActive) return "Repair action is inactive";
        if (action.AssetTypeId.HasValue && action.AssetTypeId != asset.AssetTypeId)
            return "Repair action is not compatible with the asset type";

        if (record.ComponentTypeId.HasValue)
        {
            var component = await _uow.ComponentTypes.GetAsync(x => x.Id == record.ComponentTypeId && !x.IsDeleted);
            if (component == null) return "Component type not found";
            if (!component.IsActive) return "Component type is inactive";
            var membership = await _uow.AssetComponents.GetAsync(x => x.AssetId == record.AssetId
                && x.ComponentTypeId == record.ComponentTypeId && !x.IsDeleted);
            if (membership == null) return "Component type does not belong to the asset";
        }
        if (record.DocumentId.HasValue
            && await _uow.Documents.GetAsync(x => x.Id == record.DocumentId && !x.IsDeleted) == null)
            return "Document not found";

        var price = await _uow.PriceItems.GetAsync(x => x.RepairActionId == record.RepairActionId
            && x.Year == period.Year && !x.IsDeleted);
        if (price == null) return $"No price item exists for the repair action in year {period.Year}";
        if (price.UnitPrice < 0 || price.UnitPrice > 9999999999999999.99m
            || string.IsNullOrWhiteSpace(price.Unit) || price.Unit.Length > 50)
            return "Price item contains invalid unit or price";

        decimal amount;
        try { amount = decimal.Round(checked(record.Quantity * price.UnitPrice), 2, MidpointRounding.AwayFromZero); }
        catch (OverflowException) { return "Calculated amount exceeds numeric(18,2)"; }
        if (amount > 9999999999999999.99m) return "Calculated amount exceeds numeric(18,2)";
        record.PriceItemId = price.Id;
        record.Unit = price.Unit;
        record.UnitPriceSnapshot = price.UnitPrice;
        record.AmountSnapshot = amount;
        return null;
    }

    private static ApiResponse Missing() => new ApiResponse().SetNotFound(message: "Repair record not found");
}

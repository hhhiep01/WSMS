using Application.Common;
using Application.Interface;
using Application.Request.DamageCause;
using Application.Response;
using Application.Response.DamageCause;
using Domain.Entity;
using Microsoft.AspNetCore.Http;

namespace Application.Services;

public class DamageCauseService : IDamageCauseService
{
    private readonly IUnitOfWork _uow;
    private readonly IHttpContextAccessor _http;
    public DamageCauseService(IUnitOfWork uow, IHttpContextAccessor http) { _uow = uow; _http = http; }
    private bool ActiveOnly => _http.HttpContext?.User.IsInRole("ADMIN") != true;

    public async Task<ApiResponse> GetAllAsync(DamageCauseQueryRequest request)
    {
        var (items, count) = await _uow.DamageCauses.GetPagedAsync(request, ActiveOnly);
        return new ApiResponse().SetOk(new PagedResult<DamageCauseResponse>(items.Select(Map), count, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByIdAsync(Guid id)
    {
        var activeOnly = ActiveOnly;
        var cause = await _uow.DamageCauses.GetAsync(x => x.Id == id && !x.IsDeleted && (!activeOnly || x.IsActive));
        return cause == null ? Missing() : new ApiResponse().SetOk(Map(cause));
    }

    public async Task<ApiResponse> CreateAsync(CreateDamageCauseRequest request)
    {
        var error = await ValidateAsync(request);
        if (error != null) return new ApiResponse().SetBadRequest(message: error);
        var cause = new DamageCause { CauseCode = Normalize(request.CauseCode), CauseName = request.CauseName.Trim() };
        await _uow.DamageCauses.AddAsync(cause);
        await _uow.SaveChangeAsync();
        return new ApiResponse().SetOk("Create damage cause successfully");
    }

    public async Task<ApiResponse> UpdateAsync(Guid id, UpdateDamageCauseRequest request)
    {
        var cause = await _uow.DamageCauses.GetAsync(x => x.Id == id && !x.IsDeleted);
        if (cause == null) return Missing();
        var error = await ValidateAsync(request, id);
        if (error != null) return new ApiResponse().SetBadRequest(message: error);
        cause.CauseCode = Normalize(request.CauseCode);
        cause.CauseName = request.CauseName.Trim();
        cause.IsActive = request.IsActive;
        cause.ModifiedDate = VietnamTime.Now;
        await _uow.SaveChangeAsync();
        return new ApiResponse().SetOk("Update damage cause successfully");
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        var cause = await _uow.DamageCauses.GetAsync(x => x.Id == id && !x.IsDeleted);
        if (cause == null) return Missing();
        cause.IsActive = false;
        cause.ModifiedDate = VietnamTime.Now;
        await _uow.SaveChangeAsync();
        return new ApiResponse().SetOk("Deactivate damage cause successfully");
    }

    private async Task<string?> ValidateAsync(CreateDamageCauseRequest request, Guid? excludedId = null)
    {
        if (string.IsNullOrWhiteSpace(request.CauseName)) return "Damage cause name is required";
        var code = Normalize(request.CauseCode);
        return code != null && await _uow.DamageCauses.ExistsByCodeAsync(code, excludedId)
            ? "Damage cause code already exists" : null;
    }
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static ApiResponse Missing() => new ApiResponse().SetNotFound(message: "Damage cause not found");
    private static DamageCauseResponse Map(DamageCause x) => new()
    {
        Id = x.Id, CauseCode = x.CauseCode, CauseName = x.CauseName, IsActive = x.IsActive,
        CreatedDate = x.CreatedDate, ModifiedDate = x.ModifiedDate
    };
}

using Application.Interface;
using Application.Request.MaintenancePeriod;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controller;

[Route("api/maintenance-periods")]
[ApiController]
[Authorize(Roles = "ADMIN,USER")]
public class MaintenancePeriodController : ControllerBase
{
    private readonly IMaintenancePeriodService _service;

    public MaintenancePeriodController(IMaintenancePeriodService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] MaintenancePeriodQueryRequest request)
    {
        var result = await _service.GetAllAsync(request);
        return StatusCode((int)result.StatusCode, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);
        return StatusCode((int)result.StatusCode, result);
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Create(
        [FromBody] CreateMaintenancePeriodRequest request)
    {
        var result = await _service.CreateAsync(request);
        return StatusCode((int)result.StatusCode, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateMaintenancePeriodRequest request)
    {
        var result = await _service.UpdateAsync(id, request);
        return StatusCode((int)result.StatusCode, result);
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> ChangeStatus(
        Guid id,
        [FromBody] ChangeMaintenancePeriodStatusRequest request)
    {
        var result = await _service.ChangeStatusAsync(id, request);
        return StatusCode((int)result.StatusCode, result);
    }
}

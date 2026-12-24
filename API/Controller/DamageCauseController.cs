using Application.Interface;
using Application.Request.DamageCause;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controller;

[Route("api/damage-causes")]
[ApiController]
[Authorize(Roles = "ADMIN,USER")]
public class DamageCauseController : ControllerBase
{
    private readonly IDamageCauseService _service;
    public DamageCauseController(IDamageCauseService service) { _service = service; }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] DamageCauseQueryRequest request)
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
    [HttpPost, Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Create([FromBody] CreateDamageCauseRequest request)
    {
        var result = await _service.CreateAsync(request);
        return StatusCode((int)result.StatusCode, result);
    }
    [HttpPut("{id:guid}"), Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDamageCauseRequest request)
    {
        var result = await _service.UpdateAsync(id, request);
        return StatusCode((int)result.StatusCode, result);
    }
    [HttpDelete("{id:guid}"), Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _service.DeleteAsync(id);
        return StatusCode((int)result.StatusCode, result);
    }
}

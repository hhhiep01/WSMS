using Application.Interface;
using Application.Common;
using Application.Request.RepairReport;
using Application.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controller;

[Route("api/repair-records/report")]
[ApiController]
[Authorize(Roles = "ADMIN,USER")]
public class RepairReportController : ControllerBase
{
    private readonly IRepairReportService _service;

    public RepairReportController(IRepairReportService service)
    {
        _service = service;
    }

    [HttpGet("export")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Export([FromQuery] RepairReportQueryRequest request)
    {
        try
        {
            var file = await _service.ExportAsync(request);
            return File(file.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.FileName);
        }
        catch (ReportExportException ex)
        {
            return BadRequest(new ApiResponse().SetBadRequest(message: ex.Message));
        }
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary([FromQuery] RepairReportQueryRequest request)
    {
        var result = await _service.GetSummaryAsync(request);
        return StatusCode((int)result.StatusCode, result);
    }

    [HttpGet("details")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDetails([FromQuery] RepairReportQueryRequest request)
    {
        var result = await _service.GetDetailsAsync(request);
        return StatusCode((int)result.StatusCode, result);
    }

    [HttpGet("by-route")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByRoute([FromQuery] RepairReportQueryRequest request)
    {
        var result = await _service.GetByRouteAsync(request);
        return StatusCode((int)result.StatusCode, result);
    }
}

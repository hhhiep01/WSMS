using Application.Interface;
using Application.Response.Report;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controller
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "ADMIN,TP,PP")]
    public class ReportController : ControllerBase
    {
        private readonly IReportExportService _service;

        public ReportController(IReportExportService service)
        {
            _service = service;
        }

        [HttpGet("evaluation-period/{periodId:guid}/employees/{userId:guid}/excel")]
        public async Task<IActionResult> ExportEmployee(Guid periodId, Guid userId)
        {
            var result = await _service.ExportEmployeeEvaluationAsync(periodId, userId);
            return ToFileResult(result);
        }

        [HttpGet("evaluation-period/{periodId:guid}/excel")]
        public async Task<IActionResult> ExportPeriod(Guid periodId)
        {
            var result = await _service.ExportPeriodEvaluationAsync(periodId);
            return ToFileResult(result);
        }

        private IActionResult ToFileResult(Application.Response.ApiResponse result)
        {
            if (!result.IsSuccess)
            {
                return StatusCode((int)result.StatusCode, result);
            }

            var file = (ReportFileResult)result.Result!;
            return File(file.Content, file.ContentType, file.FileName);
        }
    }
}

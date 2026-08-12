using Application.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controller
{
    [Authorize(Roles = "ADMIN,NV,TP,PP")]
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly IPersonalDashboardService _service;

        public DashboardController(IPersonalDashboardService service)
        {
            _service = service;
        }

        [HttpGet("my-overview")]
        public async Task<IActionResult> GetMyOverview([FromQuery] Guid? periodId)
        {
            var result = await _service.GetOverviewAsync(periodId);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpGet("my-attention-tasks")]
        public async Task<IActionResult> GetMyAttentionTasks([FromQuery] Guid? periodId, [FromQuery] int? limit)
        {
            var result = await _service.GetAttentionTasksAsync(periodId, limit);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }
}

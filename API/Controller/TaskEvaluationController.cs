using Application.Interface;
using Application.Request.Task;
using Application.Request.TaskEvaluation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controller
{
    [Route("api/Task")]
    [ApiController]
    public class TaskEvaluationController : ControllerBase
    {
        private readonly ITaskEvaluationService _service;

        public TaskEvaluationController(ITaskEvaluationService service)
        {
            _service = service;
        }

        [Authorize(Roles = "TP,PP")]
        [HttpGet("waiting-evaluation")]
        public async Task<IActionResult> GetWaitingEvaluation([FromQuery] TaskQueryRequest request)
        {
            var result = await _service.GetWaitingEvaluationAsync(request);
            return StatusCode((int)result.StatusCode, result);
        }

        [Authorize(Roles = "TP,PP")]
        [HttpPost("{taskId:guid}/evaluate")]
        public async Task<IActionResult> Evaluate(Guid taskId, [FromBody] EvaluateTaskRequest request)
        {
            var result = await _service.EvaluateAsync(taskId, request);
            return StatusCode((int)result.StatusCode, result);
        }

        [Authorize]
        [HttpGet("{taskId:guid}/evaluations")]
        public async Task<IActionResult> GetHistory(Guid taskId)
        {
            var result = await _service.GetHistoryAsync(taskId);
            return StatusCode((int)result.StatusCode, result);
        }
    }
}

using Application.Interface;
using Application.Request.PeriodResult;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controller
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class PeriodResultController : ControllerBase
    {
        private readonly IPeriodResultService _service;

        public PeriodResultController(IPeriodResultService service)
        {
            _service = service;
        }

        [HttpGet("{periodId:guid}/my-result")]
        public async Task<IActionResult> GetMyResult(Guid periodId)
        {
            var result = await _service.GetMyResultAsync(periodId);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPut("{periodId:guid}/self-proposal")]
        public async Task<IActionResult> UpdateSelfProposal(Guid periodId, [FromBody] UpdateSelfProposalRequest request)
        {
            var result = await _service.UpdateSelfProposalAsync(periodId, request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost("{periodId:guid}/submit")]
        public async Task<IActionResult> Submit(Guid periodId)
        {
            var result = await _service.SubmitAsync(periodId);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpGet("{periodId:guid}/summary")]
        [Authorize(Roles = "ADMIN,TP,PP")]
        public async Task<IActionResult> GetSummary(
            Guid periodId,
            [FromQuery] PeriodEvaluationSummaryQueryRequest request)
        {
            var result = await _service.GetSummaryAsync(periodId, request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }
}

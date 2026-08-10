using Application.Interface;
using Application.Request.SelfEvaluation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controller
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class SelfEvaluationController : ControllerBase
    {
        private readonly ISelfEvaluationService _service;

        public SelfEvaluationController(ISelfEvaluationService service)
        {
            _service = service;
        }

        [HttpGet("{periodId:guid}")]
        public async Task<IActionResult> Get(Guid periodId)
        {
            var result = await _service.GetAsync(periodId);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPut("{periodId:guid}")]
        public async Task<IActionResult> Save(Guid periodId, [FromBody] SaveSelfEvaluationRequest request)
        {
            var result = await _service.SaveAsync(periodId, request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }
}

using Application.Interface;
using Application.Request.PeriodReview;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controller
{
    [Authorize(Roles = "TP,PP")]
    [Route("api/[controller]")]
    [ApiController]
    public class PeriodReviewController : ControllerBase
    {
        private readonly IPeriodReviewService _service;

        public PeriodReviewController(IPeriodReviewService service)
        {
            _service = service;
        }

        [HttpGet("{periodId:guid}/employees")]
        public async Task<IActionResult> GetEmployees(Guid periodId)
        {
            var result = await _service.GetEmployeesAsync(periodId);
            return StatusCode((int)result.StatusCode, result);
        }

        [HttpGet("{periodId:guid}/employees/{userId:guid}")]
        public async Task<IActionResult> GetEmployeeDetail(Guid periodId, Guid userId)
        {
            var result = await _service.GetEmployeeDetailAsync(periodId, userId);
            return StatusCode((int)result.StatusCode, result);
        }

        [HttpPut("{periodId:guid}/employees/{userId:guid}")]
        public async Task<IActionResult> Review(Guid periodId, Guid userId, [FromBody] ReviewPeriodResultRequest request)
        {
            var result = await _service.ReviewAsync(periodId, userId, request);
            return StatusCode((int)result.StatusCode, result);
        }
    }
}

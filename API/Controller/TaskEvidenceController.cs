using Application.Interface;
using Application.Request.TaskEvidence;
using Application.Response.TaskEvidence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controller
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TaskEvidenceController : ControllerBase
    {
        private readonly ITaskEvidenceService _service;

        public TaskEvidenceController(ITaskEvidenceService service)
        {
            _service = service;
        }

        [HttpGet("~/api/Task/{taskId:guid}/evidences")]
        public async Task<IActionResult> GetByTask(Guid taskId)
        {
            var result = await _service.GetByTaskAsync(taskId);
            return StatusCode((int)result.StatusCode, result);
        }

        [HttpPost("~/api/Task/{taskId:guid}/evidences")]
        public async Task<IActionResult> Create(Guid taskId, [FromBody] CreateTaskEvidenceRequest request)
        {
            var result = await _service.CreateAsync(taskId, request);
            return StatusCode((int)result.StatusCode, result);
        }

        [HttpPost("~/api/Task/{taskId:guid}/evidences/file")]
        public async Task<IActionResult> UploadFile(Guid taskId, [FromForm] UploadTaskEvidenceRequest request)
        {
            var result = await _service.UploadFileAsync(taskId, request);
            return StatusCode((int)result.StatusCode, result);
        }

        [HttpPut("{evidenceId:guid}")]
        public async Task<IActionResult> Update(Guid evidenceId, [FromBody] UpdateTaskEvidenceRequest request)
        {
            var result = await _service.UpdateAsync(evidenceId, request);
            return StatusCode((int)result.StatusCode, result);
        }

        [HttpDelete("{evidenceId:guid}")]
        public async Task<IActionResult> Delete(Guid evidenceId)
        {
            var result = await _service.DeleteAsync(evidenceId);
            return StatusCode((int)result.StatusCode, result);
        }

        [HttpGet("{evidenceId:guid}/download")]
        public async Task<IActionResult> Download(Guid evidenceId)
        {
            var result = await _service.DownloadAsync(evidenceId);
            if (!result.IsSuccess)
            {
                return StatusCode((int)result.StatusCode, result);
            }

            var file = (TaskEvidenceDownloadResult)result.Result!;
            return File(file.Stream, file.ContentType, file.FileName);
        }
    }
}

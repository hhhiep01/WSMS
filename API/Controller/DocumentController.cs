using Application.Interface;
using Application.Request.Document;
using Application.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controller;

[Route("api/documents")]
[ApiController]
[Authorize(Roles = "ADMIN,USER")]
public class DocumentController : ControllerBase
{
    private readonly IDocumentService _service;
    public DocumentController(IDocumentService service) { _service = service; }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] DocumentQueryRequest request)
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
    public async Task<IActionResult> Create([FromBody] CreateDocumentRequest request)
    {
        var result = await _service.CreateAsync(request);
        return StatusCode((int)result.StatusCode, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDocumentRequest request)
    {
        var result = await _service.UpdateAsync(id, request);
        return StatusCode((int)result.StatusCode, result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _service.DeleteAsync(id);
        return StatusCode((int)result.StatusCode, result);
    }

    [HttpPost("{id:guid}/file")]
    [Authorize(Roles = "ADMIN")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadFile(Guid id, [FromForm] UploadDocumentFileRequest request)
    {
        var result = await _service.UploadFileAsync(id, request);
        return StatusCode((int)result.StatusCode, result);
    }

    [HttpGet("{id:guid}/file")]
    public async Task<IActionResult> DownloadFile(Guid id)
    {
        var file = await _service.DownloadFileAsync(id);
        if (file == null)
        {
            var result = new ApiResponse().SetNotFound(message: "Document or file not found");
            return StatusCode((int)result.StatusCode, result);
        }
        return File(file.Value.Content, "application/octet-stream", file.Value.FileName);
    }
}

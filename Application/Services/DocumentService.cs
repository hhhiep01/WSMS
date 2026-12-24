using System.Net;
using Application.Common;
using Application.Interface;
using Application.Request.Document;
using Application.Response;
using Application.Response.Document;
using AutoMapper;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Services;

public class DocumentService : IDocumentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IClaimService _claims;
    private readonly IFileStorageService _storage;
    private readonly FileStorageOptions _options;
    private readonly ILogger<DocumentService> _logger;

    public DocumentService(IUnitOfWork unitOfWork, IMapper mapper, IClaimService claims,
        IFileStorageService storage, IOptions<FileStorageOptions> options, ILogger<DocumentService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _claims = claims;
        _storage = storage;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ApiResponse> GetAllAsync(DocumentQueryRequest request)
    {
        var (documents, totalCount) = await _unitOfWork.Documents.GetPagedAsync(request);
        return new ApiResponse().SetOk(new PagedResult<DocumentResponse>(
            _mapper.Map<IEnumerable<DocumentResponse>>(documents), totalCount, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByIdAsync(Guid id)
    {
        var document = await _unitOfWork.Documents.GetByIdWithCreatorAsync(id);
        return document == null ? Missing() : new ApiResponse().SetOk(_mapper.Map<DocumentResponse>(document));
    }

    public async Task<ApiResponse> CreateAsync(CreateDocumentRequest request)
    {
        var document = _mapper.Map<Document>(request);
        document.CreatedBy = _claims.GetUserClaim().Id;
        await _unitOfWork.Documents.AddAsync(document);
        await _unitOfWork.SaveChangeAsync();
        return new ApiResponse().SetOk(new { document.Id });
    }

    public async Task<ApiResponse> UpdateAsync(Guid id, UpdateDocumentRequest request)
    {
        var document = await _unitOfWork.Documents.GetAsync(x => x.Id == id && !x.IsDeleted);
        if (document == null) return Missing();
        _mapper.Map(request, document);
        Stamp(document);
        try { await _unitOfWork.SaveChangeAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict(); }
        return new ApiResponse().SetOk("Update document successfully");
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        var document = await _unitOfWork.Documents.GetAsync(x => x.Id == id && !x.IsDeleted);
        if (document == null) return Missing();
        await _unitOfWork.Documents.RemoveByIdAsync(id);
        // Commit first: a failed FK/concurrency check must not destroy the current file.
        try { await _unitOfWork.SaveChangeAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict(); }
        await TryDeleteFileAsync(document.FilePath);
        return new ApiResponse().SetOk("Delete document successfully");
    }

    public async Task<ApiResponse> UploadFileAsync(Guid id, UploadDocumentFileRequest request)
    {
        var document = await _unitOfWork.Documents.GetAsync(x => x.Id == id && !x.IsDeleted);
        if (document == null) return Missing();
        var file = request.File;
        if (file == null || file.Length == 0)
            return new ApiResponse().SetBadRequest(message: "A non-empty file is required");
        if (file.Length > (long)_options.MaxFileSizeMb * 1024 * 1024)
            return new ApiResponse().SetBadRequest(message: $"File must not exceed {_options.MaxFileSizeMb} MB");
        var extension = Path.GetExtension(file.FileName);
        if (!_options.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            return new ApiResponse().SetBadRequest(message: "File extension is not allowed");

        var uploaded = await _storage.UploadAsync(file, "documents");
        var previousKey = document.FilePath;
        document.FilePath = uploaded.StorageKey;
        Stamp(document);
        try
        {
            await _unitOfWork.SaveChangeAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            await TryDeleteFileAsync(uploaded.StorageKey);
            return Conflict();
        }
        catch
        {
            await TryDeleteFileAsync(uploaded.StorageKey);
            throw;
        }
        await TryDeleteFileAsync(previousKey);
        return new ApiResponse().SetOk(new { document.FilePath });
    }

    public async Task<(Stream Content, string FileName)?> DownloadFileAsync(Guid id)
    {
        var document = await _unitOfWork.Documents.GetByIdWithCreatorAsync(id);
        if (document?.FilePath == null) return null;
        var stream = await _storage.GetAsync(document.FilePath);
        return stream == null ? null : (stream, Path.GetFileName(document.FilePath));
    }

    private void Stamp(Document document)
    {
        document.ModifiedBy = _claims.GetUserClaim().Id;
        document.ModifiedDate = VietnamTime.Now;
    }

    private async Task TryDeleteFileAsync(string? key)
    {
        if (string.IsNullOrEmpty(key)) return;
        try { await _storage.DeleteAsync(key); }
        catch (Exception exception)
        {
            // A committed metadata operation remains successful; retain diagnostics for manual cleanup.
            _logger.LogWarning(exception, "Unable to clean up Document storage key {StorageKey}", key);
        }
    }

    private static ApiResponse Missing() => new ApiResponse().SetNotFound(message: "Document or file not found");
    private static ApiResponse Conflict() => new ApiResponse().SetApiResponse(
        HttpStatusCode.Conflict, false, "Document changed concurrently; reload and retry");
}

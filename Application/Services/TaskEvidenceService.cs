using Application.Common;
using Application.Interface;
using Application.Request.TaskEvidence;
using Application.Response;
using Application.Response.TaskEvidence;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net;

namespace Application.Services
{
    public class TaskEvidenceService : ITaskEvidenceService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClaimService _claimService;
        private readonly IFileStorageService _fileStorageService;
        private readonly FileStorageOptions _fileStorageOptions;

        public TaskEvidenceService(
            IUnitOfWork unitOfWork,
            IClaimService claimService,
            IFileStorageService fileStorageService,
            IOptions<FileStorageOptions> fileStorageOptions)
        {
            _unitOfWork = unitOfWork;
            _claimService = claimService;
            _fileStorageService = fileStorageService;
            _fileStorageOptions = fileStorageOptions.Value;
        }

        public async Task<ApiResponse> GetByTaskAsync(Guid taskId)
        {
            var response = new ApiResponse();
            var claimResponse = TryGetClaim(out var claim);
            if (claimResponse != null)
            {
                return claimResponse;
            }

            var task = await GetTaskWithPeriodAsync(taskId);
            if (task == null)
            {
                return response.SetNotFound(message: "Task not found");
            }

            var accessResponse = await ValidateCanViewAsync(task, claim);
            if (accessResponse != null)
            {
                return accessResponse;
            }

            var evidences = await _unitOfWork.TaskEvidences.GetByTaskIdAsync(taskId);
            return response.SetOk(evidences.Select(TaskEvidenceResponse.FromEntity));
        }

        public async Task<ApiResponse> CreateAsync(Guid taskId, CreateTaskEvidenceRequest request)
        {
            var response = new ApiResponse();
            var claimResponse = TryGetClaim(out var claim);
            if (claimResponse != null)
            {
                return claimResponse;
            }

            var task = await GetTaskWithPeriodAsync(taskId);
            if (task == null)
            {
                return response.SetNotFound(message: "Task not found");
            }

            var modifyResponse = ValidateCanModify(task, claim);
            if (modifyResponse != null)
            {
                return modifyResponse;
            }

            var validationResponse = ValidateCreateRequest(request);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            var evidence = new TaskEvidence
            {
                Id = Guid.NewGuid(),
                TaskId = taskId,
                EvidenceType = request.EvidenceType,
                DocumentNumber = request.EvidenceType == EvidenceType.DOCUMENT
                    ? request.DocumentNumber?.Trim()
                    : null,
                DocumentDate = request.EvidenceType == EvidenceType.DOCUMENT
                    ? request.DocumentDate
                    : null,
                Description = request.Description?.Trim(),
                FileUrl = request.EvidenceType == EvidenceType.LINK
                    ? request.FileUrl?.Trim()
                    : null,
                UploadedBy = claim.Id
            };

            await _unitOfWork.TaskEvidences.AddAsync(evidence);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Create task evidence successfully");
        }

        public async Task<ApiResponse> UploadFileAsync(Guid taskId, UploadTaskEvidenceRequest request)
        {
            var response = new ApiResponse();
            var claimResponse = TryGetClaim(out var claim);
            if (claimResponse != null)
            {
                return claimResponse;
            }

            var task = await GetTaskWithPeriodAsync(taskId);
            if (task == null)
            {
                return response.SetNotFound(message: "Task not found");
            }

            var modifyResponse = ValidateCanModify(task, claim);
            if (modifyResponse != null)
            {
                return modifyResponse;
            }

            var fileValidationResponse = ValidateFile(request.File);
            if (fileValidationResponse != null)
            {
                return fileValidationResponse;
            }

            FileStorageResult? storedFile = null;
            try
            {
                storedFile = await _fileStorageService.UploadAsync(
                    request.File!,
                    $"task-evidences/{taskId}");

                var evidence = new TaskEvidence
                {
                    Id = Guid.NewGuid(),
                    TaskId = taskId,
                    EvidenceType = EvidenceType.FILE,
                    Description = request.Description?.Trim(),
                    FileName = storedFile.OriginalFileName,
                    FileUrl = storedFile.StorageKey,
                    ContentType = storedFile.ContentType,
                    FileSize = storedFile.FileSize,
                    UploadedBy = claim.Id
                };

                await _unitOfWork.TaskEvidences.AddAsync(evidence);
                await _unitOfWork.SaveChangeAsync();

                return response.SetOk("Upload task evidence successfully");
            }
            catch
            {
                if (storedFile != null)
                {
                    await _fileStorageService.DeleteAsync(storedFile.StorageKey);
                }

                throw;
            }
        }

        public async Task<ApiResponse> UpdateAsync(Guid evidenceId, UpdateTaskEvidenceRequest request)
        {
            var response = new ApiResponse();
            var claimResponse = TryGetClaim(out var claim);
            if (claimResponse != null)
            {
                return claimResponse;
            }

            var evidence = await _unitOfWork.TaskEvidences.GetWithDetailsAsync(evidenceId);
            if (evidence == null)
            {
                return response.SetNotFound(message: "Task evidence not found");
            }

            var modifyResponse = ValidateCanModify(evidence.Task, claim);
            if (modifyResponse != null)
            {
                return modifyResponse;
            }

            var validationResponse = ValidateUpdateRequest(evidence, request);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            switch (evidence.EvidenceType)
            {
                case EvidenceType.DOCUMENT:
                    evidence.DocumentNumber = request.DocumentNumber?.Trim();
                    evidence.DocumentDate = request.DocumentDate;
                    evidence.Description = request.Description?.Trim();
                    break;
                case EvidenceType.LINK:
                    evidence.FileUrl = request.FileUrl?.Trim();
                    evidence.Description = request.Description?.Trim();
                    break;
                case EvidenceType.FILE:
                    evidence.Description = request.Description?.Trim();
                    break;
            }

            evidence.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update task evidence successfully");
        }

        public async Task<ApiResponse> DeleteAsync(Guid evidenceId)
        {
            var response = new ApiResponse();
            var claimResponse = TryGetClaim(out var claim);
            if (claimResponse != null)
            {
                return claimResponse;
            }

            var evidence = await _unitOfWork.TaskEvidences.GetWithDetailsAsync(evidenceId);
            if (evidence == null)
            {
                return response.SetNotFound(message: "Task evidence not found");
            }

            var modifyResponse = ValidateCanModify(evidence.Task, claim);
            if (modifyResponse != null)
            {
                return modifyResponse;
            }

            if (evidence.EvidenceType == EvidenceType.FILE && !string.IsNullOrWhiteSpace(evidence.FileUrl))
            {
                await _fileStorageService.DeleteAsync(evidence.FileUrl);
            }

            await _unitOfWork.TaskEvidences.RemoveByIdAsync(evidenceId);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Delete task evidence successfully");
        }

        public async Task<ApiResponse> DownloadAsync(Guid evidenceId)
        {
            var response = new ApiResponse();
            var claimResponse = TryGetClaim(out var claim);
            if (claimResponse != null)
            {
                return claimResponse;
            }

            var evidence = await _unitOfWork.TaskEvidences.GetWithDetailsAsync(evidenceId);
            if (evidence == null)
            {
                return response.SetNotFound(message: "Task evidence not found");
            }

            if (evidence.EvidenceType != EvidenceType.FILE || string.IsNullOrWhiteSpace(evidence.FileUrl))
            {
                return response.SetBadRequest(message: "Task evidence is not a file");
            }

            var accessResponse = await ValidateCanViewAsync(evidence.Task, claim);
            if (accessResponse != null)
            {
                return accessResponse;
            }

            var stream = await _fileStorageService.GetAsync(evidence.FileUrl);
            if (stream == null)
            {
                return response.SetNotFound(message: "Evidence file not found");
            }

            return response.SetOk(new TaskEvidenceDownloadResult
            {
                Stream = stream,
                FileName = evidence.FileName ?? "evidence-file",
                ContentType = string.IsNullOrWhiteSpace(evidence.ContentType)
                    ? "application/octet-stream"
                    : evidence.ContentType
            });
        }

        private ApiResponse? TryGetClaim(out ClaimDTO claim)
        {
            try
            {
                claim = _claimService.GetUserClaim();
                return null;
            }
            catch
            {
                claim = new ClaimDTO();
                return new ApiResponse().SetApiResponse(
                    HttpStatusCode.Unauthorized,
                    false,
                    "User claim not found");
            }
        }

        private async Task<WorkTask?> GetTaskWithPeriodAsync(Guid taskId)
        {
            return await _unitOfWork.WorkTasks.GetAsync(
                x => x.Id == taskId,
                query => query.Include(x => x.Period));
        }

        private ApiResponse? ValidateCanModify(WorkTask task, ClaimDTO claim)
        {
            var lockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(task.Period);
            if (lockResponse != null)
            {
                return lockResponse;
            }

            if (task.AssigneeId != claim.Id)
            {
                return new ApiResponse().SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "Only assignee can modify task evidence");
            }

            if (task.Period.Status != PeriodStatus.ACTIVE)
            {
                return new ApiResponse().SetBadRequest(message: "Only tasks in active evaluation periods can modify evidence");
            }

            if (task.Status != WorkTaskStatus.IN_PROGRESS
                && task.Status != WorkTaskStatus.REVISION_REQUIRED)
            {
                return new ApiResponse().SetBadRequest(message: "Evidence can only be modified when task is IN_PROGRESS or REVISION_REQUIRED");
            }

            return null;
        }

        private async Task<ApiResponse?> ValidateCanViewAsync(WorkTask task, ClaimDTO claim)
        {
            if (task.AssigneeId == claim.Id || task.AssignedBy == claim.Id)
            {
                return null;
            }

            if (string.Equals(claim.Role, "ADMIN", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (IsManagerRole(claim.Role))
            {
                var user = await _unitOfWork.UserAccounts.GetAsync(x => x.Id == claim.Id);
                if (user?.OrganizationId == task.Period.OrganizationId)
                {
                    return null;
                }
            }

            return new ApiResponse().SetApiResponse(
                HttpStatusCode.Forbidden,
                false,
                "You don't have permission to view task evidence");
        }

        private ApiResponse? ValidateCreateRequest(CreateTaskEvidenceRequest request)
        {
            if (!Enum.IsDefined(request.EvidenceType))
            {
                return new ApiResponse().SetBadRequest(message: "Evidence type is invalid");
            }

            return request.EvidenceType switch
            {
                EvidenceType.DOCUMENT => ValidateDocument(request.DocumentNumber),
                EvidenceType.LINK => ValidateLink(request.FileUrl),
                EvidenceType.FILE => new ApiResponse().SetBadRequest(message: "Use file upload endpoint for FILE evidence"),
                _ => new ApiResponse().SetBadRequest(message: "Evidence type is invalid")
            };
        }

        private ApiResponse? ValidateUpdateRequest(TaskEvidence evidence, UpdateTaskEvidenceRequest request)
        {
            return evidence.EvidenceType switch
            {
                EvidenceType.DOCUMENT => ValidateDocument(request.DocumentNumber),
                EvidenceType.LINK => ValidateLink(request.FileUrl),
                EvidenceType.FILE => null,
                _ => new ApiResponse().SetBadRequest(message: "Evidence type is invalid")
            };
        }

        private static ApiResponse? ValidateDocument(string? documentNumber)
        {
            return string.IsNullOrWhiteSpace(documentNumber)
                ? new ApiResponse().SetBadRequest(message: "Document number is required")
                : null;
        }

        private static ApiResponse? ValidateLink(string? fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl))
            {
                return new ApiResponse().SetBadRequest(message: "File URL is required");
            }

            return Uri.TryCreate(fileUrl.Trim(), UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? null
                : new ApiResponse().SetBadRequest(message: "File URL must be a valid http or https URL");
        }

        private ApiResponse? ValidateFile(Microsoft.AspNetCore.Http.IFormFile? file)
        {
            if (file == null)
            {
                return new ApiResponse().SetBadRequest(message: "File is required");
            }

            if (file.Length <= 0)
            {
                return new ApiResponse().SetBadRequest(message: "File is empty");
            }

            var maxFileSize = _fileStorageOptions.MaxFileSizeMb * 1024L * 1024L;
            if (file.Length > maxFileSize)
            {
                return new ApiResponse().SetBadRequest(message: $"File size must be less than or equal to {_fileStorageOptions.MaxFileSizeMb} MB");
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var isAllowed = _fileStorageOptions.AllowedExtensions
                .Any(x => string.Equals(x, extension, StringComparison.OrdinalIgnoreCase));
            if (!isAllowed)
            {
                return new ApiResponse().SetBadRequest(message: "File extension is not supported");
            }

            return null;
        }

        private static bool IsManagerRole(string? role)
        {
            return string.Equals(role, "TP", StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "PP", StringComparison.OrdinalIgnoreCase);
        }
    }
}

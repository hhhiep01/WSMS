using Application.Common;
using Application.Interface;
using Application.Request.SelfEvaluation;
using Application.Response;
using Application.Response.SelfEvaluation;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Application.Services
{
    public class SelfEvaluationService : ISelfEvaluationService
    {
        private const decimal CommonCriteriaMaxTotalScore = 30;

        private readonly IUnitOfWork _unitOfWork;
        private readonly IClaimService _claimService;

        public SelfEvaluationService(IUnitOfWork unitOfWork, IClaimService claimService)
        {
            _unitOfWork = unitOfWork;
            _claimService = claimService;
        }

        public async Task<ApiResponse> GetAsync(Guid periodId)
        {
            var response = new ApiResponse();
            var context = await GetSelfEvaluationContextAsync(periodId);
            if (context.ErrorResponse != null)
            {
                return context.ErrorResponse;
            }

            var criteria = await _unitOfWork.CommonCriteria.GetAllAsync(
                x => x.OrganizationId == context.Period!.OrganizationId && x.IsActive,
                query => query.Include(x => x.Parent),
                pageIndex: 1,
                pageSize: int.MaxValue);

            var scores = await _unitOfWork.EmployeeCriterionScores.GetByPeriodUserAsync(periodId, context.User!.Id);
            var scoreByCriterionId = scores.ToDictionary(x => x.CriterionId);
            var items = criteria.Where(x => x.CriterionType == CriterionType.ITEM).ToList();

            var result = new SelfEvaluationResponse
            {
                PeriodId = periodId,
                TotalMaxScore = items.Sum(x => x.MaxScore),
                TotalSelfScore = scores
                    .Where(x => x.Criterion.CriterionType == CriterionType.ITEM)
                    .Sum(x => x.SelfScore),
                Criteria = BuildTree(criteria, scoreByCriterionId)
            };

            return response.SetOk(result);
        }

        public async Task<ApiResponse> SaveAsync(Guid periodId, SaveSelfEvaluationRequest request)
        {
            var response = new ApiResponse();
            var context = await GetSelfEvaluationContextAsync(periodId);
            if (context.ErrorResponse != null)
            {
                return context.ErrorResponse;
            }

            var lockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(context.Period!);
            if (lockResponse != null)
            {
                return lockResponse;
            }

            if (!CanSelfEvaluate(context.Period!.Status))
            {
                return response.SetBadRequest(message: "Self evaluation is only allowed in ACTIVE or EVALUATING periods");
            }

            if (request.Criteria == null || request.Criteria.Count == 0)
            {
                return response.SetBadRequest(message: "Criteria are required");
            }

            var duplicateCriterionId = request.Criteria
                .GroupBy(x => x.CriterionId)
                .FirstOrDefault(x => x.Count() > 1)
                ?.Key;
            if (duplicateCriterionId.HasValue)
            {
                return response.SetBadRequest(message: $"Duplicate criterion id: {duplicateCriterionId}");
            }

            var criterionIds = request.Criteria.Select(x => x.CriterionId).ToHashSet();
            var criteria = await _unitOfWork.CommonCriteria.GetAllAsync(
                x => criterionIds.Contains(x.Id),
                pageIndex: 1,
                pageSize: int.MaxValue);
            var criterionById = criteria.ToDictionary(x => x.Id);

            foreach (var item in request.Criteria)
            {
                var validationResponse = ValidateScoreRequest(item, criterionById, context.Period.OrganizationId);
                if (validationResponse != null)
                {
                    return validationResponse;
                }
            }

            var totalSelfScore = request.Criteria.Sum(x => x.SelfScore);
            if (totalSelfScore > CommonCriteriaMaxTotalScore)
            {
                return response.SetBadRequest(message: "Total self score must not exceed 30");
            }

            var existingScores = await _unitOfWork.EmployeeCriterionScores.GetByPeriodUserAsync(periodId, context.User!.Id);
            var existingByCriterionId = existingScores.ToDictionary(x => x.CriterionId);
            var now = VietnamTime.Now;

            foreach (var item in request.Criteria)
            {
                if (existingByCriterionId.TryGetValue(item.CriterionId, out var existingScore))
                {
                    existingScore.IsMet = item.IsMet;
                    existingScore.SelfScore = item.SelfScore;
                    existingScore.SelfNote = string.IsNullOrWhiteSpace(item.SelfNote) ? null : item.SelfNote.Trim();
                    existingScore.ModifiedDate = now;
                    existingScore.ModifiedBy = context.User.Id;
                    continue;
                }

                await _unitOfWork.EmployeeCriterionScores.AddAsync(new EmployeeCriterionScore
                {
                    PeriodId = periodId,
                    UserId = context.User.Id,
                    CriterionId = item.CriterionId,
                    IsMet = item.IsMet,
                    SelfScore = item.SelfScore,
                    SelfNote = string.IsNullOrWhiteSpace(item.SelfNote) ? null : item.SelfNote.Trim(),
                    CreatedBy = context.User.Id
                });
            }

            await _unitOfWork.SaveChangeAsync();
            return response.SetOk("Save self evaluation successfully");
        }

        private async Task<SelfEvaluationContext> GetSelfEvaluationContextAsync(Guid periodId)
        {
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return new SelfEvaluationContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Unauthorized, false, "User claim not found")
                };
            }

            var user = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == claim.Id,
                query => query.Include(x => x.Role));
            if (user == null)
            {
                return new SelfEvaluationContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Forbidden, false, "Current user was not found")
                };
            }

            if (!user.OrganizationId.HasValue)
            {
                return new SelfEvaluationContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Forbidden, false, "Current user organization was not found")
                };
            }

            var period = await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == periodId);
            if (period == null)
            {
                return new SelfEvaluationContext
                {
                    ErrorResponse = response.SetNotFound(message: "Evaluation period not found")
                };
            }

            if (period.OrganizationId != user.OrganizationId.Value)
            {
                return new SelfEvaluationContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Forbidden, false, "You cannot access self evaluation from another organization")
                };
            }

            return new SelfEvaluationContext
            {
                Period = period,
                User = user
            };
        }

        private static ApiResponse? ValidateScoreRequest(
            SaveSelfCriterionScoreRequest item,
            Dictionary<Guid, CommonCriterion> criterionById,
            Guid organizationId)
        {
            if (item.CriterionId == Guid.Empty)
            {
                return new ApiResponse().SetBadRequest(message: "Criterion is required");
            }

            if (!criterionById.TryGetValue(item.CriterionId, out var criterion))
            {
                return new ApiResponse().SetBadRequest(message: "Criterion not found");
            }

            if (!criterion.IsActive)
            {
                return new ApiResponse().SetBadRequest(message: "Criterion is inactive");
            }

            if (criterion.OrganizationId != organizationId)
            {
                return new ApiResponse().SetBadRequest(message: "Criterion does not belong to this evaluation period organization");
            }

            if (criterion.CriterionType != CriterionType.ITEM)
            {
                return new ApiResponse().SetBadRequest(message: "Only item criteria can be scored");
            }

            if (item.SelfScore < 0 || item.SelfScore > criterion.MaxScore)
            {
                return new ApiResponse().SetBadRequest(message: "Self score must be between 0 and criterion max score");
            }

            if (!item.IsMet && item.SelfScore != 0)
            {
                return new ApiResponse().SetBadRequest(message: "Self score must be 0 when criterion is not met");
            }

            return null;
        }

        private static List<SelfEvaluationCriterionResponse> BuildTree(
            List<CommonCriterion> criteria,
            Dictionary<Guid, EmployeeCriterionScore> scoreByCriterionId)
        {
            var orderedCriteria = criteria
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code)
                .ThenBy(x => x.Id)
                .ToList();
            var responseById = orderedCriteria.ToDictionary(
                x => x.Id,
                x => ToCriterionResponse(x, scoreByCriterionId));
            var roots = new List<SelfEvaluationCriterionResponse>();

            foreach (var criterion in orderedCriteria)
            {
                var item = responseById[criterion.Id];
                if (criterion.ParentId.HasValue && responseById.TryGetValue(criterion.ParentId.Value, out var parent))
                {
                    parent.Children.Add(item);
                }
                else
                {
                    roots.Add(item);
                }
            }

            return roots;
        }

        private static SelfEvaluationCriterionResponse ToCriterionResponse(
            CommonCriterion criterion,
            Dictionary<Guid, EmployeeCriterionScore> scoreByCriterionId)
        {
            scoreByCriterionId.TryGetValue(criterion.Id, out var score);

            return new SelfEvaluationCriterionResponse
            {
                Id = criterion.Id,
                Code = criterion.Code,
                Content = criterion.Content,
                CriterionType = criterion.CriterionType,
                MaxScore = criterion.MaxScore,
                SortOrder = criterion.SortOrder,
                IsMet = criterion.CriterionType == CriterionType.ITEM ? score?.IsMet : null,
                SelfScore = criterion.CriterionType == CriterionType.ITEM ? score?.SelfScore ?? 0 : null,
                SelfNote = criterion.CriterionType == CriterionType.ITEM ? score?.SelfNote : null
            };
        }

        private static bool CanSelfEvaluate(PeriodStatus status)
        {
            return status == PeriodStatus.ACTIVE || status == PeriodStatus.EVALUATING;
        }

        private class SelfEvaluationContext
        {
            public EvaluationPeriod? Period { get; set; }
            public UserAccount? User { get; set; }
            public ApiResponse? ErrorResponse { get; set; }
        }
    }
}

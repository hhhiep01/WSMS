using Application.Response;
using Domain.Entity;

namespace Application.Common
{
    public static class EvaluationPeriodLockPolicy
    {
        public static ApiResponse? ValidateUnlocked(EvaluationPeriod period)
        {
            return period.Status == Domain.Enums.PeriodStatus.LOCKED
                ? new ApiResponse().SetBadRequest(message: "Evaluation period is locked.")
                : null;
        }
    }
}

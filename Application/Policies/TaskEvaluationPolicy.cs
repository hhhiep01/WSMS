using Domain.Entity;
using Domain.Enums;

namespace Application.Policies
{
    public static class TaskEvaluationPolicy
    {
        public static bool IsManager(UserAccount? user)
        {
            return string.Equals(user?.Role?.Code, "TP", StringComparison.OrdinalIgnoreCase)
                || string.Equals(user?.Role?.Code, "PP", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsSameOrganization(UserAccount user, WorkTask task)
        {
            return user.OrganizationId.HasValue
                && user.OrganizationId.Value == task.Period.OrganizationId;
        }

        public static bool CanEvaluateInPeriod(PeriodStatus status)
        {
            return status == PeriodStatus.ACTIVE || status == PeriodStatus.EVALUATING;
        }

        public static bool CanViewHistory(
            WorkTask task,
            UserAccount? currentUser,
            Guid currentUserId)
        {
            if (currentUser == null)
            {
                return false;
            }

            if (task.AssigneeId == currentUserId || task.AssignedBy == currentUserId)
            {
                return true;
            }

            if (string.Equals(currentUser.Role?.Code, "ADMIN", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return IsManager(currentUser)
                && currentUser.OrganizationId == task.Period.OrganizationId;
        }
    }
}

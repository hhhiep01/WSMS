using Domain.Entity;
using Domain.Enums;

namespace Application.Policies
{
    public static class TaskPolicy
    {
        public static bool CanCreateTask(string? roleCode)
        {
            return string.Equals(roleCode, "TP", StringComparison.OrdinalIgnoreCase)
                || string.Equals(roleCode, "PP", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsAssignedDateWithinPeriod(
            DateOnly assignedDate,
            EvaluationPeriod period)
        {
            return assignedDate >= period.StartDate && assignedDate <= period.EndDate;
        }

        public static bool IsDueDateWithinPeriod(DateOnly dueDate, EvaluationPeriod period)
        {
            return dueDate <= period.EndDate;
        }

        public static bool CanUpdateWorkflowFields(
            WorkTask task,
            WorkTaskStatus requestedStatus,
            DateOnly? requestedCompletedDate)
        {
            return requestedStatus == task.Status
                && requestedCompletedDate == task.CompletedDate;
        }
    }
}

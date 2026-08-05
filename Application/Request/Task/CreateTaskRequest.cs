namespace Application.Request.Task
{
    public class CreateTaskRequest
    {
        public Guid PeriodId { get; set; }
        public Guid WorkTemplateId { get; set; }
        public Guid AssigneeId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateOnly AssignedDate { get; set; }
        public DateOnly DueDate { get; set; }
    }
}

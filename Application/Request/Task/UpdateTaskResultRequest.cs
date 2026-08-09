namespace Application.Request.Task
{
    public class UpdateTaskResultRequest
    {
        public decimal ProgressPercent { get; set; }
        public string? ResultDescription { get; set; }
    }
}

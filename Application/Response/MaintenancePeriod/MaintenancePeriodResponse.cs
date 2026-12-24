namespace Application.Response.MaintenancePeriod;

public class MaintenancePeriodResponse
{
    public Guid Id { get; set; }
    public int Year { get; set; }
    public int Quarter { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
    public Guid? CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? CreatedDate { get; set; }
}

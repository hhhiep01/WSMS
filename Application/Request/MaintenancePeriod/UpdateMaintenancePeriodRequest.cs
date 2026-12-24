namespace Application.Request.MaintenancePeriod;

public class UpdateMaintenancePeriodRequest
{
    public int Year { get; set; }
    public int Quarter { get; set; }
    public string? Note { get; set; }
}

namespace Domain.Entity;

public class MaintenancePeriod : Base
{
    public Guid Id { get; set; }
    public int Year { get; set; }
    public int Quarter { get; set; }
    public string Status { get; set; } = MaintenancePeriodStatuses.Open;
    public string? Note { get; set; }

    public UserAccount CreatedByAccount { get; set; } = null!;
}

public static class MaintenancePeriodStatuses
{
    public const string Open = "OPEN";
    public const string Locked = "LOCKED";

    public static bool IsSupported(string? status)
    {
        return string.Equals(status, Open, StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, Locked, StringComparison.OrdinalIgnoreCase);
    }
}

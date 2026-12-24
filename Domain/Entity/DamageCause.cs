namespace Domain.Entity;

public class DamageCause : Base
{
    public Guid Id { get; set; }
    public string? CauseCode { get; set; }
    public string CauseName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

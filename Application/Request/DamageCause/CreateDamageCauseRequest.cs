namespace Application.Request.DamageCause;

public class CreateDamageCauseRequest
{
    public string? CauseCode { get; set; }
    public string CauseName { get; set; } = string.Empty;
}

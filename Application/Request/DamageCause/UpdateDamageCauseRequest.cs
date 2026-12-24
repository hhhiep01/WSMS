namespace Application.Request.DamageCause;

public class UpdateDamageCauseRequest : CreateDamageCauseRequest
{
    public bool IsActive { get; set; } = true;
}

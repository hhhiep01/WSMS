namespace Application.Response.DamageCause;

public class DamageCauseResponse
{
    public Guid Id { get; set; }
    public string? CauseCode { get; set; }
    public string CauseName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

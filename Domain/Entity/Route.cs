namespace Domain.Entity;

public class Route : Base
{
    public Guid Id { get; set; }
    public string RouteCode { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

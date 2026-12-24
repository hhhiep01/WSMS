namespace Application.Request.PriceItem;

public class CreatePriceItemRequest
{
    public Guid RepairActionId { get; set; }
    public int Year { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal? UnitPrice { get; set; }
    public string? Note { get; set; }
}

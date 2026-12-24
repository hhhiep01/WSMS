namespace Application.Response.Asset;

public class AssetResponse
{
    public Guid Id { get; set; }

    public Guid RouteId { get; set; }
    public string RouteCode { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;

    public Guid? AssetTypeId { get; set; }
    public string? AssetTypeName { get; set; }

    public string? SourceCode { get; set; }
    public string AssetName { get; set; } = string.Empty;
    public string? ManagementSymbol { get; set; }
    public string? QcvnCode { get; set; }

    public string? GisChainage { get; set; }
    public string? GisBank { get; set; }
    public decimal? GisX { get; set; }
    public decimal? GisY { get; set; }

    public string? PortcoastChainage { get; set; }
    public string? PortcoastBank { get; set; }
    public decimal? PortcoastX { get; set; }
    public decimal? PortcoastY { get; set; }

    public string? Note { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

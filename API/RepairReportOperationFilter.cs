using API.Controller;
using Application.Response;
using Application.Response.RepairReport;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace API;

// Document the concrete Result of the existing non-generic ApiResponse wrapper.
public class RepairReportOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType != typeof(RepairReportController)) return;
        if (context.MethodInfo.Name == nameof(RepairReportController.Export))
        {
            operation.Description = "XLSX file download. ADMIN: system-wide; USER: authenticated account's own RepairRecords only. Same AND filters as reports. All matching rows; pagination is ignored (normal query validation still applies). Empty scope produces a valid workbook.";
            operation.Responses["200"].Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] = new()
                {
                    Schema = new OpenApiSchema { Type = "string", Format = "binary" }
                }
            };
            operation.Responses["400"].Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/json"] = new() { Schema = context.SchemaGenerator.GenerateSchema(typeof(ApiResponse), context.SchemaRepository) }
            };
            return;
        }
        var resultType = context.MethodInfo.Name switch
        {
            nameof(RepairReportController.GetSummary) => typeof(RepairReportSummaryResponse),
            nameof(RepairReportController.GetDetails) => typeof(PagedResult<RepairReportDetailItem>),
            nameof(RepairReportController.GetByRoute) => typeof(List<RepairReportByRouteItem>),
            _ => null
        };
        if (resultType == null || !operation.Responses.TryGetValue("200", out var response)) return;
        var wrapper = context.SchemaGenerator.GenerateSchema(typeof(ApiResponse), context.SchemaRepository);
        var result = context.SchemaGenerator.GenerateSchema(resultType, context.SchemaRepository);
        foreach (var content in response.Content.Values)
        {
            content.Schema = new OpenApiSchema
            {
                AllOf = new List<OpenApiSchema>
                {
                    wrapper,
                    new()
                    {
                        Type = "object",
                        Properties = new Dictionary<string, OpenApiSchema> { ["result"] = result }
                    }
                }
            };
        }
        operation.Description = context.MethodInfo.Name == nameof(RepairReportController.GetDetails)
            ? "ADMIN: system-wide; USER: authenticated account's own RepairRecords only. All filters combine with AND. Details use PageNumber/PageSize after ownership filtering."
            : "ADMIN: system-wide; USER: authenticated account's own RepairRecords only. All filters combine with AND. PageNumber/PageSize do not limit totals/groups.";
    }
}

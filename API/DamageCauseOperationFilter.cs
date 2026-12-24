using API.Controller;
using Application.Response;
using Application.Response.DamageCause;
using Application.Response.RepairRecord;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace API;

// Describe the existing non-generic ApiResponse.result without changing runtime contracts.
public class DamageCauseOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var controller = context.MethodInfo.DeclaringType;
        if (controller != typeof(DamageCauseController) && controller != typeof(RepairRecordController)) return;
        var isCause = controller == typeof(DamageCauseController);
        operation.Description = isCause
            ? "ADMIN manages all causes; USER can read active causes only. DELETE deactivates; PUT IsActive=true reactivates. CauseCode is optional, trimmed and unique when supplied."
            : "ADMIN: all records; USER: own records. Create/update requires an active DamageCauseId or nonblank custom Cause. Selected cause overrides client text. Cause is historical; DamageCauseName is the current master label.";
        Type? resultType = context.MethodInfo.Name switch
        {
            "GetAll" => isCause ? typeof(PagedResult<DamageCauseResponse>) : typeof(PagedResult<RepairRecordResponse>),
            "GetById" => isCause ? typeof(DamageCauseResponse) : typeof(RepairRecordResponse),
            _ => null
        };
        if (resultType == null) return;
        operation.Responses["200"] = new OpenApiResponse
        {
            Description = "Success",
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/json"] = new()
                {
                    Schema = new OpenApiSchema
                    {
                        AllOf = new List<OpenApiSchema>
                        {
                            context.SchemaGenerator.GenerateSchema(typeof(ApiResponse), context.SchemaRepository),
                            new()
                            {
                                Type = "object", Properties = new Dictionary<string, OpenApiSchema>
                                {
                                    ["result"] = context.SchemaGenerator.GenerateSchema(resultType, context.SchemaRepository)
                                }
                            }
                        }
                    }
                }
            }
        };
    }
}

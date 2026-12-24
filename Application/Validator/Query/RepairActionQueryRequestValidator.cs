using Application.Request.RepairAction;

namespace Application.Validator.Query;

public class RepairActionQueryRequestValidator
    : PagedQueryRequestValidator<RepairActionQueryRequest>
{
    public RepairActionQueryRequestValidator()
    {
        ValidateOptionalId(x => x.AssetTypeId);
    }
}

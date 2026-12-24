using Application.Request.RepairRecord;
using FluentValidation;
namespace Application.Validator.Query;

public class RepairRecordQueryRequestValidator : PagedQueryRequestValidator<RepairRecordQueryRequest>
{
    public RepairRecordQueryRequestValidator()
    {
        ValidateOptionalId(x => x.PeriodId);
        ValidateOptionalId(x => x.RouteId);
        ValidateOptionalId(x => x.AssetId);
        ValidateOptionalId(x => x.RepairActionId);
        ValidateOptionalId(x => x.ComponentTypeId);
        ValidateOptionalId(x => x.DocumentId);
        ValidateOptionalId(x => x.CreatedBy);
        RuleFor(x => x.Year).InclusiveBetween(1, 9999).When(x => x.Year.HasValue);
        RuleFor(x => x.Quarter).InclusiveBetween(1, 4).When(x => x.Quarter.HasValue);
    }
}

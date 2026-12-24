using Application.Request.RepairRecord;
using FluentValidation;
namespace Application.Validator.RepairRecord;

public class CreateRepairRecordRequestValidator : AbstractValidator<CreateRepairRecordRequest>
{
    public CreateRepairRecordRequestValidator()
    {
        RuleFor(x => x.PeriodId).NotEmpty();
        RuleFor(x => x.AssetId).NotEmpty();
        RuleFor(x => x.RepairActionId).NotEmpty();
        RuleFor(x => x.ComponentTypeId).Must(id => !id.HasValue || id != Guid.Empty);
        RuleFor(x => x.DocumentId).Must(id => !id.HasValue || id != Guid.Empty);
        RuleFor(x => x.DamageCauseId).Must(id => !id.HasValue || id != Guid.Empty);
        RuleFor(x => x.Cause).Must(x => !string.IsNullOrWhiteSpace(x))
            .When(x => !x.DamageCauseId.HasValue).WithMessage("Select a damage cause or provide custom Cause text");
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(999999999999999.999m)
            .Must(value => decimal.Round(value, 3) == value)
            .WithMessage("Quantity must have at most 3 decimal places");
    }
}

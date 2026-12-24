using Application.Request.MaintenancePeriod;
using Domain.Entity;
using FluentValidation;

namespace Application.Validator.MaintenancePeriod;

public class CreateMaintenancePeriodRequestValidator
    : AbstractValidator<CreateMaintenancePeriodRequest>
{
    public CreateMaintenancePeriodRequestValidator()
    {
        AddPeriodRules();
    }

    private void AddPeriodRules()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(1, 9999);

        RuleFor(x => x.Quarter)
            .InclusiveBetween(1, 4);
    }
}

public class UpdateMaintenancePeriodRequestValidator
    : AbstractValidator<UpdateMaintenancePeriodRequest>
{
    public UpdateMaintenancePeriodRequestValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(1, 9999);

        RuleFor(x => x.Quarter)
            .InclusiveBetween(1, 4);
    }
}

public class ChangeMaintenancePeriodStatusRequestValidator
    : AbstractValidator<ChangeMaintenancePeriodStatusRequest>
{
    public ChangeMaintenancePeriodStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(MaintenancePeriodStatuses.IsSupported)
            .WithMessage("Status must be OPEN or LOCKED.");
    }
}

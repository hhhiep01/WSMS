using Application.Request.MaintenancePeriod;
using Domain.Entity;
using FluentValidation;

namespace Application.Validator.Query;

public class MaintenancePeriodQueryRequestValidator
    : PagedQueryRequestValidator<MaintenancePeriodQueryRequest>
{
    public MaintenancePeriodQueryRequestValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(1, 9999)
            .When(x => x.Year.HasValue);

        RuleFor(x => x.Quarter)
            .InclusiveBetween(1, 4)
            .When(x => x.Quarter.HasValue);

        RuleFor(x => x.Status)
            .Must(MaintenancePeriodStatuses.IsSupported)
            .WithMessage("Status must be OPEN or LOCKED.")
            .When(x => !string.IsNullOrWhiteSpace(x.Status));
    }
}

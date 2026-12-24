using Application.Request.DamageCause;
using Application.Validator.Query;
using FluentValidation;

namespace Application.Validator.DamageCause;

public class CreateDamageCauseRequestValidator : AbstractValidator<CreateDamageCauseRequest>
{
    public CreateDamageCauseRequestValidator()
    {
        RuleFor(x => x.CauseCode).MaximumLength(100);
        RuleFor(x => x.CauseName).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(255);
    }
}

public class UpdateDamageCauseRequestValidator : AbstractValidator<UpdateDamageCauseRequest>
{
    public UpdateDamageCauseRequestValidator() => Include(new CreateDamageCauseRequestValidator());
}

public class DamageCauseQueryRequestValidator : PagedQueryRequestValidator<DamageCauseQueryRequest> { }

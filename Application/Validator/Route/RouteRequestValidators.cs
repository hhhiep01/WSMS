using Application.Request.Route;
using FluentValidation;

namespace Application.Validator.Route;

public class CreateRouteRequestValidator : AbstractValidator<CreateRouteRequest>
{
    public CreateRouteRequestValidator()
    {
        RuleFor(x => x.RouteCode)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.RouteName)
            .NotEmpty()
            .MaximumLength(500);
    }
}

public class UpdateRouteRequestValidator : AbstractValidator<UpdateRouteRequest>
{
    public UpdateRouteRequestValidator()
    {
        RuleFor(x => x.RouteCode)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.RouteName)
            .NotEmpty()
            .MaximumLength(500);
    }
}

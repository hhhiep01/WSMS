using Application.Request.Role;
using FluentValidation;

namespace Application.Validator.Role;

public class CreateRoleRequestValidator : AbstractValidator<CreateRoleRequest>
{
    public CreateRoleRequestValidator()
    {
        Include(new RoleRequestValidator<CreateRoleRequest>());
    }
}

public class UpdateRoleRequestValidator : AbstractValidator<UpdateRoleRequest>
{
    public UpdateRoleRequestValidator()
    {
        Include(new RoleRequestValidator<UpdateRoleRequest>());
    }
}

internal class RoleRequestValidator<TRequest> : AbstractValidator<TRequest>
{
    public RoleRequestValidator()
    {
        RuleFor(request => GetCode(request))
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(request => GetName(request))
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(request => GetDescription(request)!)
            .MaximumLength(500)
            .When(request => !string.IsNullOrWhiteSpace(GetDescription(request)));
    }

    private static string GetCode(TRequest request) => request switch
    {
        CreateRoleRequest create => create.Code,
        UpdateRoleRequest update => update.Code,
        _ => string.Empty
    };

    private static string GetName(TRequest request) => request switch
    {
        CreateRoleRequest create => create.Name,
        UpdateRoleRequest update => update.Name,
        _ => string.Empty
    };

    private static string? GetDescription(TRequest request) => request switch
    {
        CreateRoleRequest create => create.Description,
        UpdateRoleRequest update => update.Description,
        _ => null
    };
}

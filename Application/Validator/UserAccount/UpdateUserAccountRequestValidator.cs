using Application.Request.UserAccount;
using FluentValidation;

namespace Application.Validator.UserAccount;

public class UpdateUserAccountRequestValidator : AbstractValidator<UpdateUserAccountRequest>
{
    public UpdateUserAccountRequestValidator()
    {
        RuleFor(x => x.Email!)
            .EmailAddress()
            .MaximumLength(255)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.FullName!)
            .MaximumLength(100)
            .When(x => !string.IsNullOrWhiteSpace(x.FullName));

        RuleFor(x => x.RoleId)
            .Must(id => !id.HasValue || id.Value != Guid.Empty)
            .WithMessage("RoleId must be a valid identifier.");
    }
}

using Application.Request.UserAccount;
using FluentValidation;

namespace Application.Validator.UserAccount
{
    public class CreateUserAccountRequestValidator : AbstractValidator<CreateUserAccountRequest>
    {
        public CreateUserAccountRequestValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty()
                .EmailAddress()
                .MaximumLength(255);

            RuleFor(x => x.FullName)
                .MaximumLength(100)
                .When(x => !string.IsNullOrWhiteSpace(x.FullName));

            RuleFor(x => x.RoleId)
                .Must(id => !id.HasValue || id.Value != Guid.Empty)
                .WithMessage("RoleId must be a valid identifier.");

            RuleFor(x => x.Password)
                .ApplyTemporaryPasswordPolicy();
        }
    }
}

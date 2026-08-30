using Application.Request.UserAccount;
using FluentValidation;

namespace Application.Validator.UserAccount
{
    public class UserRegisterRequestValidator : AbstractValidator<UserRegisterRequest>
    {
        public UserRegisterRequestValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty()
                .EmailAddress()
                .MaximumLength(255);

            RuleFor(x => x.FullName)
                .NotEmpty()
                .MaximumLength(100);

            RuleFor(x => x.RoleId)
                .Must(id => !id.HasValue || id.Value != Guid.Empty)
                .WithMessage("RoleId must be a valid identifier.");

            RuleFor(x => x.Password)
                .ApplyPasswordPolicy();

            RuleFor(x => x.ConfirmPassword)
                .NotEmpty()
                .WithMessage("Password confirmation is required.")
                .Equal(x => x.Password)
                .WithMessage("Password confirmation does not match.");
        }
    }
}

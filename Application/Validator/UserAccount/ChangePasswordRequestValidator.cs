using Application.Request.UserAccount;
using FluentValidation;

namespace Application.Validator.UserAccount
{
    public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
    {
        public ChangePasswordRequestValidator()
        {
            RuleFor(x => x.CurrentPassword)
                .NotEmpty()
                .WithMessage("Current password is required.");

            RuleFor(x => x.NewPassword)
                .ApplyPasswordPolicy();

            RuleFor(x => x.ConfirmNewPassword)
                .NotEmpty()
                .WithMessage("Password confirmation is required.")
                .Equal(x => x.NewPassword)
                .WithMessage("Password confirmation does not match.");
        }
    }
}

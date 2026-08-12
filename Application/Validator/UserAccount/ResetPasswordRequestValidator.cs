using Application.Request.UserAccount;
using FluentValidation;

namespace Application.Validator.UserAccount
{
    public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
    {
        public ResetPasswordRequestValidator()
        {
            RuleFor(x => x.NewPassword)
                .ApplyTemporaryPasswordPolicy();

            RuleFor(x => x.ConfirmNewPassword)
                .NotEmpty()
                .WithMessage("Password confirmation is required.")
                .Equal(x => x.NewPassword)
                .WithMessage("Password confirmation does not match.");
        }
    }
}

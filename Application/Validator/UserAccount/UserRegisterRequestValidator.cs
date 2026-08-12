using Application.Request.UserAccount;
using FluentValidation;

namespace Application.Validator.UserAccount
{
    public class UserRegisterRequestValidator : AbstractValidator<UserRegisterRequest>
    {
        public UserRegisterRequestValidator()
        {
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

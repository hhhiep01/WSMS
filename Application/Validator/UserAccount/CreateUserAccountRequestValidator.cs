using Application.Request.UserAccount;
using FluentValidation;

namespace Application.Validator.UserAccount
{
    public class CreateUserAccountRequestValidator : AbstractValidator<CreateUserAccountRequest>
    {
        public CreateUserAccountRequestValidator()
        {
            RuleFor(x => x.Password)
                .ApplyTemporaryPasswordPolicy();
        }
    }
}

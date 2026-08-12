using FluentValidation;

namespace Application.Validator.UserAccount
{
    public static class PasswordValidationExtensions
    {
        public static IRuleBuilderOptions<T, string> ApplyPasswordPolicy<T>(
            this IRuleBuilder<T, string> ruleBuilder)
        {
            return ruleBuilder
                .NotEmpty().WithMessage("Password is required.")
                .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
                .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
                .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
                .Matches("[0-9]").WithMessage("Password must contain a number.")
                .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain a special character.");
        }

        public static IRuleBuilderOptions<T, string> ApplyTemporaryPasswordPolicy<T>(
            this IRuleBuilder<T, string> ruleBuilder)
        {
            return ruleBuilder
                .NotEmpty().WithMessage("Password is required.")
                .MinimumLength(5).WithMessage("Temporary password must be at least 5 characters.");
        }
    }
}

using Application.Request.PeriodReview;
using FluentValidation;

namespace Application.Validator.PeriodReview
{
    public class ReviewPeriodResultRequestValidator : AbstractValidator<ReviewPeriodResultRequest>
    {
        public ReviewPeriodResultRequestValidator()
        {
            RuleFor(x => x.ManagerScore)
                .NotNull()
                .WithMessage("Manager score is required.")
                .InclusiveBetween(0, 100)
                .WithMessage("Manager score must be between 0 and 100.");

            RuleFor(x => x.ManagerProposedRating)
                .NotNull()
                .WithMessage("Manager proposed rating is required.")
                .IsInEnum()
                .WithMessage("Manager proposed rating is invalid.");
        }
    }
}

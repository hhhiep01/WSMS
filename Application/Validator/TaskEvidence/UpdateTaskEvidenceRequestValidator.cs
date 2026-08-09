using Application.Request.TaskEvidence;
using FluentValidation;

namespace Application.Validator.TaskEvidence
{
    public class UpdateTaskEvidenceRequestValidator : AbstractValidator<UpdateTaskEvidenceRequest>
    {
        public UpdateTaskEvidenceRequestValidator()
        {
            When(x => !string.IsNullOrWhiteSpace(x.FileUrl), () =>
            {
                RuleFor(x => x.FileUrl)
                    .Must(BeHttpUrl)
                    .WithMessage("File URL must be a valid http or https URL.");
            });
        }

        private static bool BeHttpUrl(string? value)
        {
            return Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}

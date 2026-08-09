using Application.Request.TaskEvidence;
using Domain.Enums;
using FluentValidation;

namespace Application.Validator.TaskEvidence
{
    public class CreateTaskEvidenceRequestValidator : AbstractValidator<CreateTaskEvidenceRequest>
    {
        public CreateTaskEvidenceRequestValidator()
        {
            RuleFor(x => x.EvidenceType)
                .Must(Enum.IsDefined)
                .WithMessage("Evidence type is invalid.");

            When(x => x.EvidenceType == EvidenceType.DOCUMENT, () =>
            {
                RuleFor(x => x.DocumentNumber)
                    .NotEmpty()
                    .WithMessage("Document number is required.");
            });

            When(x => x.EvidenceType == EvidenceType.LINK, () =>
            {
                RuleFor(x => x.FileUrl)
                    .NotEmpty()
                    .WithMessage("File URL is required.")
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

using Application.Request.Document;
using FluentValidation;
namespace Application.Validator.Document;
public class UpdateDocumentRequestValidator : AbstractValidator<UpdateDocumentRequest>
{
    public UpdateDocumentRequestValidator()
    {
        RuleFor(x => x.DocumentName).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(255);
        RuleFor(x => x.DocumentNumber).MaximumLength(100);
    }
}

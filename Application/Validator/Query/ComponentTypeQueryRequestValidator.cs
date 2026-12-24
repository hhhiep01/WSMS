using Application.Request.ComponentType;
using FluentValidation;

namespace Application.Validator.Query;

public class ComponentTypeQueryRequestValidator :
    PagedQueryRequestValidator<ComponentTypeQueryRequest>
{
    public ComponentTypeQueryRequestValidator()
    {
        RuleFor(x => x.ComponentGroup)
            .MaximumLength(100);
    }
}

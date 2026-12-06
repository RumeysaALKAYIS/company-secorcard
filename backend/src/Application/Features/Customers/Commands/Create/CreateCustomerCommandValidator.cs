using FluentValidation;

namespace Application.Features.Customers.Commands.Create;

public class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerCommandValidator()
    {
        RuleFor(c => c.Title).NotEmpty().MaximumLength(CustomerFieldRules.TitleMaxLength);
        RuleFor(c => c.Contact).MaximumLength(CustomerFieldRules.ContactMaxLength);
        RuleFor(c => c.Tags).Must(t => t is null || t.Count <= CustomerFieldRules.MaxTags);
        RuleForEach(c => c.Tags).NotEmpty().MaximumLength(CustomerFieldRules.TagMaxLength);
    }
}

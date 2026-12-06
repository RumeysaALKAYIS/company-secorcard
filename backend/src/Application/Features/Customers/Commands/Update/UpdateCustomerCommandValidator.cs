using FluentValidation;

namespace Application.Features.Customers.Commands.Update;

public class UpdateCustomerCommandValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Title).NotEmpty().MaximumLength(CustomerFieldRules.TitleMaxLength);
        RuleFor(c => c.Contact).MaximumLength(CustomerFieldRules.ContactMaxLength);
        RuleFor(c => c.Tags).Must(t => t is null || t.Count <= CustomerFieldRules.MaxTags);
        RuleForEach(c => c.Tags).NotEmpty().MaximumLength(CustomerFieldRules.TagMaxLength);
    }
}

using FluentValidation;

namespace Application.Features.Customers.Queries.GetList;

public class GetListCustomerQueryValidator : AbstractValidator<GetListCustomerQuery>
{
    public GetListCustomerQueryValidator()
    {
        RuleFor(q => q.PageRequest.PageIndex).GreaterThanOrEqualTo(0);
        RuleFor(q => q.PageRequest.PageSize).InclusiveBetween(1, 100);
    }
}

using Application.Features.Customers.Constants;
using Application.Features.Customers.Dtos;
using Application.Features.Customers.Rules;
using Application.Services.Repositories;
using Domain.Entities;
using NArchitecture.Core.Application.Pipelines.Authorization;
using NArchitecture.Core.Mediator;

namespace Application.Features.Customers.Queries.GetById;

public class GetByIdCustomerQuery : IRequest<CustomerResponse>, ISecuredRequest
{
    public Guid Id { get; set; }

    public string[] Roles => [CustomersOperationClaims.Read];

    public class GetByIdCustomerQueryHandler : IRequestHandler<GetByIdCustomerQuery, CustomerResponse>
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly CustomerBusinessRules _customerBusinessRules;

        public GetByIdCustomerQueryHandler(ICustomerRepository customerRepository, CustomerBusinessRules customerBusinessRules)
        {
            _customerRepository = customerRepository;
            _customerBusinessRules = customerBusinessRules;
        }

        public async Task<CustomerResponse> Handle(GetByIdCustomerQuery request, CancellationToken cancellationToken)
        {
            Customer? customer = await _customerRepository.GetAsync(
                predicate: c => c.Id == request.Id,
                enableTracking: false,
                cancellationToken: cancellationToken
            );
            await _customerBusinessRules.CustomerShouldExist(customer);
            return CustomerResponse.From(customer!);
        }
    }
}

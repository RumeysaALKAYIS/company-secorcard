using Application.Features.Customers.Constants;
using Application.Features.Customers.Dtos;
using Application.Features.Customers.Rules;
using Application.Services.Repositories;
using Domain.Entities;
using NArchitecture.Core.Application.Pipelines.Authorization;
using NArchitecture.Core.Mediator;

namespace Application.Features.Customers.Commands.Update;

public class UpdateCustomerCommand : IRequest<CustomerResponse>, ISecuredRequest
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Contact { get; set; }
    public List<string>? Tags { get; set; }

    public string[] Roles => [CustomersOperationClaims.Write];

    public class UpdateCustomerCommandHandler : IRequestHandler<UpdateCustomerCommand, CustomerResponse>
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly CustomerBusinessRules _customerBusinessRules;

        public UpdateCustomerCommandHandler(ICustomerRepository customerRepository, CustomerBusinessRules customerBusinessRules)
        {
            _customerRepository = customerRepository;
            _customerBusinessRules = customerBusinessRules;
        }

        public async Task<CustomerResponse> Handle(UpdateCustomerCommand request, CancellationToken cancellationToken)
        {
            Customer? customer = await _customerRepository.GetAsync(
                predicate: c => c.Id == request.Id,
                cancellationToken: cancellationToken
            );
            await _customerBusinessRules.CustomerShouldExist(customer);

            customer!.Title = request.Title.Trim();
            customer.Contact = string.IsNullOrWhiteSpace(request.Contact) ? null : request.Contact.Trim();
            customer.Tags = CustomerFieldRules.NormalizeTags(request.Tags);
            Customer updated = await _customerRepository.UpdateAsync(customer, cancellationToken);
            return CustomerResponse.From(updated);
        }
    }
}

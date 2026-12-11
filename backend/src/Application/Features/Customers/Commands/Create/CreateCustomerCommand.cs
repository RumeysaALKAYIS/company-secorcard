using Application.Features.Customers.Constants;
using Application.Features.Customers.Dtos;
using Application.Services.Repositories;
using Application.Services.Tenancy;
using Domain.Entities;
using NArchitecture.Core.Application.Pipelines.Authorization;
using NArchitecture.Core.Mediator;

namespace Application.Features.Customers.Commands.Create;

/// <summary>
/// Creates a customer in the caller's organization. The organization comes only from the token
/// (ICurrentTenant); the command has no OrganizationId to bind from a request body (R8, AC-10).
/// </summary>
public class CreateCustomerCommand : IRequest<CustomerResponse>, ISecuredRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Contact { get; set; }
    public List<string>? Tags { get; set; }

    public string[] Roles => [CustomersOperationClaims.Write];

    public class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, CustomerResponse>
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly ICurrentTenant _currentTenant;

        public CreateCustomerCommandHandler(ICustomerRepository customerRepository, ICurrentTenant currentTenant)
        {
            _customerRepository = customerRepository;
            _currentTenant = currentTenant;
        }

        public async Task<CustomerResponse> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
        {
            Customer customer = new()
            {
                OrganizationId = _currentTenant.RequireOrganizationId(),
                Title = request.Title.Trim(),
                Contact = string.IsNullOrWhiteSpace(request.Contact) ? null : request.Contact.Trim(),
                Tags = CustomerFieldRules.NormalizeTags(request.Tags),
            };
            Customer added = await _customerRepository.AddAsync(customer, cancellationToken);
            return CustomerResponse.From(added);
        }
    }
}

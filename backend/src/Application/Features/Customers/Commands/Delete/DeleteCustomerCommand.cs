using Application.Features.Customers.Constants;
using Application.Features.Customers.Rules;
using Application.Services.Repositories;
using Domain.Entities;
using NArchitecture.Core.Application.Pipelines.Authorization;
using NArchitecture.Core.Mediator;

namespace Application.Features.Customers.Commands.Delete;

/// <summary>Soft delete (nArchitecture DeletedDate). Treated as an edit in the role matrix.</summary>
public class DeleteCustomerCommand : IRequest, ISecuredRequest
{
    public Guid Id { get; set; }

    public string[] Roles => [CustomersOperationClaims.Write];

    public class DeleteCustomerCommandHandler : IRequestHandler<DeleteCustomerCommand>
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly CustomerBusinessRules _customerBusinessRules;

        public DeleteCustomerCommandHandler(ICustomerRepository customerRepository, CustomerBusinessRules customerBusinessRules)
        {
            _customerRepository = customerRepository;
            _customerBusinessRules = customerBusinessRules;
        }

        public async Task Handle(DeleteCustomerCommand request, CancellationToken cancellationToken)
        {
            Customer? customer = await _customerRepository.GetAsync(
                predicate: c => c.Id == request.Id,
                cancellationToken: cancellationToken
            );
            await _customerBusinessRules.CustomerShouldExist(customer);
            await _customerRepository.DeleteAsync(customer!, cancellationToken: cancellationToken);
        }
    }
}

using Application.Features.Customers.Constants;
using Application.Features.Customers.Dtos;
using Application.Services.Repositories;
using Domain.Entities;
using NArchitecture.Core.Application.Pipelines.Authorization;
using NArchitecture.Core.Application.Requests;
using NArchitecture.Core.Application.Responses;
using NArchitecture.Core.Mediator;
using NArchitecture.Core.Persistence.Paging;

namespace Application.Features.Customers.Queries.GetList;

public class GetListCustomerQuery : IRequest<GetListResponse<CustomerResponse>>, ISecuredRequest
{
    public PageRequest PageRequest { get; set; } = new() { PageIndex = 0, PageSize = 20 };

    public string[] Roles => [CustomersOperationClaims.Read];

    public class GetListCustomerQueryHandler : IRequestHandler<GetListCustomerQuery, GetListResponse<CustomerResponse>>
    {
        private readonly ICustomerRepository _customerRepository;

        public GetListCustomerQueryHandler(ICustomerRepository customerRepository)
        {
            _customerRepository = customerRepository;
        }

        public async Task<GetListResponse<CustomerResponse>> Handle(
            GetListCustomerQuery request,
            CancellationToken cancellationToken
        )
        {
            IPaginate<Customer> page = await _customerRepository.GetListAsync(
                orderBy: q => q.OrderBy(c => c.Title).ThenBy(c => c.Id),
                index: request.PageRequest.PageIndex,
                size: request.PageRequest.PageSize,
                enableTracking: false,
                cancellationToken: cancellationToken
            );
            return new GetListResponse<CustomerResponse>
            {
                Items = page.Items.Select(CustomerResponse.From).ToList(),
                Index = page.Index,
                Size = page.Size,
                Count = page.Count,
                Pages = page.Pages,
                HasNext = page.HasNext,
                HasPrevious = page.HasPrevious,
            };
        }
    }
}

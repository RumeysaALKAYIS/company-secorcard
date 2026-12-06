using Application.Features.Customers.Commands.Create;
using Application.Features.Customers.Commands.Delete;
using Application.Features.Customers.Commands.Update;
using Application.Features.Customers.Dtos;
using Application.Features.Customers.Queries.GetById;
using Application.Features.Customers.Queries.GetList;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NArchitecture.Core.Application.Requests;
using NArchitecture.Core.Application.Responses;
using WebAPI.Controllers.Requests;

namespace WebAPI.Controllers;

/// <summary>Customers of the caller's organization. Operation claims are checked on each request (ISecuredRequest).</summary>
[Route("api/customers")]
[ApiController]
[Authorize]
public class CustomersController : BaseController
{
    public const int DefaultPageSize = 20;

    /// <summary>Paged list; without paging parameters the first page of <see cref="DefaultPageSize"/>.</summary>
    [HttpGet]
    public async Task<ActionResult<GetListResponse<CustomerResponse>>> GetList(
        CancellationToken cancellationToken,
        [FromQuery] int pageIndex = 0,
        [FromQuery] int pageSize = DefaultPageSize
    ) =>
        Ok(
            await Mediator.Send(
                new GetListCustomerQuery
                {
                    PageRequest = new PageRequest { PageIndex = pageIndex, PageSize = pageSize },
                },
                cancellationToken
            )
        );

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> GetById([FromRoute] Guid id, CancellationToken cancellationToken) =>
        Ok(await Mediator.Send(new GetByIdCustomerQuery { Id = id }, cancellationToken));

    [HttpPost]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CustomerResponse>> Create(
        [FromBody] CustomerRequest request,
        CancellationToken cancellationToken
    )
    {
        CustomerResponse created = await Mediator.Send(
            new CreateCustomerCommand
            {
                Title = request.Title,
                Contact = request.Contact,
                Tags = request.Tags?.ToList(),
            },
            cancellationToken
        );
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> Update(
        [FromRoute] Guid id,
        [FromBody] CustomerRequest request,
        CancellationToken cancellationToken
    ) =>
        Ok(
            await Mediator.Send(
                new UpdateCustomerCommand
                {
                    Id = id,
                    Title = request.Title,
                    Contact = request.Contact,
                    Tags = request.Tags?.ToList(),
                },
                cancellationToken
            )
        );

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteCustomerCommand { Id = id }, cancellationToken);
        return NoContent();
    }
}

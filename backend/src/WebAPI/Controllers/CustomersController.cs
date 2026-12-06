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
    [HttpGet]
    public async Task<ActionResult<GetListResponse<CustomerResponse>>> GetList(
        [FromQuery] PageRequest pageRequest,
        CancellationToken cancellationToken
    ) => Ok(await Mediator.Send(new GetListCustomerQuery { PageRequest = pageRequest }, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> GetById([FromRoute] Guid id, CancellationToken cancellationToken) =>
        Ok(await Mediator.Send(new GetByIdCustomerQuery { Id = id }, cancellationToken));

    [HttpPost]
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
    public async Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteCustomerCommand { Id = id }, cancellationToken);
        return NoContent();
    }
}

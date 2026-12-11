using Application.Features.Me.Queries.GetMe;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers;

[Route("api/me")]
[ApiController]
[Authorize]
public class MeController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<MeResponse>> Get(CancellationToken cancellationToken) =>
        Ok(await Mediator.Send(new GetMeQuery(), cancellationToken));
}

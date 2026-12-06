using Application.Features.Scorecard.Queries.GetSummary;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers;

[Route("api/scorecard")]
[ApiController]
[Authorize]
public class ScorecardController : BaseController
{
    [HttpGet("summary")]
    public async Task<ActionResult<ScorecardSummaryResponse>> GetSummary(CancellationToken cancellationToken) =>
        Ok(await Mediator.Send(new GetScorecardSummaryQuery(), cancellationToken));
}

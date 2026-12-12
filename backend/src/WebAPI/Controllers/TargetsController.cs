using Application.Features.Targets.Commands.SaveTargetYear;
using Application.Features.Targets.Queries.GetTargetYear;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Controllers.Requests;

namespace WebAPI.Controllers;

/// <summary>
/// Targets of the caller's organization, one fiscal year at a time (spec 0002). Reading needs
/// <c>Scorecard.Read</c>, saving <c>Targets.Write</c> (Owner only), checked on each request. There is
/// deliberately no path that changes or deletes a history record (R6).
/// </summary>
[Route("api/targets")]
[ApiController]
[Authorize]
public class TargetsController : BaseController
{
    [HttpGet("{fiscalYear:int}")]
    public async Task<ActionResult<TargetYearResponse>> Get([FromRoute] int fiscalYear, CancellationToken cancellationToken) =>
        Ok(await Mediator.Send(new GetTargetYearQuery { FiscalYear = fiscalYear }, cancellationToken));

    [HttpPut("{fiscalYear:int}")]
    [ProducesResponseType<TargetYearResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TargetYearResponse>> Save(
        [FromRoute] int fiscalYear,
        [FromBody] SaveTargetsRequest request,
        CancellationToken cancellationToken
    ) =>
        Ok(
            await Mediator.Send(
                new SaveTargetYearCommand
                {
                    FiscalYear = fiscalYear,
                    Version = request.Version,
                    Months = (request.Months ?? [])
                        .Select(m => new MonthTargetInput { Period = m.Period, Amount = m.Amount })
                        .ToList(),
                    Quarters = (request.Quarters ?? [])
                        .Select(q => new QuarterTargetInput { Quarter = q.Quarter, Amount = q.Amount })
                        .ToList(),
                },
                cancellationToken
            )
        );
}

using Microsoft.AspNetCore.Mvc;
using NArchitecture.Core.Mediator;

namespace WebAPI.Controllers;

public class BaseController : ControllerBase
{
    protected IMediator Mediator =>
        _mediator ??=
            HttpContext.RequestServices.GetService<IMediator>()
            ?? throw new InvalidOperationException("IMediator cannot be retrieved from request services.");

    private IMediator? _mediator;

    /// <summary>The connection's address, recorded on refresh tokens for audit only.</summary>
    protected string getIpAddress() => HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "unknown";
}

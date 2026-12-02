using Artemis.Application.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Artemis.IntegrationTests;

// Loaded as an application part only by JwtApiFixture, never by the real API.
[ApiController]
[Route("__tests/jwt")]
public class JwtProbeController : ControllerBase
{
    [Authorize(Roles = Roles.Administrador)]
    [HttpGet("admin")]
    public IActionResult Admin() => Ok(new
    {
        UserId = User.FindFirst(TokenClaimNames.Subject)?.Value,
        UserName = User.Identity?.Name
    });

    [Authorize(Roles = Roles.Comercio)]
    [HttpGet("commerce")]
    public IActionResult Commerce() => Ok();
}

using Artemis.Api.Services.Authentication;
using Artemis.Application.Commands.Authentication;
using Artemis.Application.DTOs.Authentication;
using Artemis.Application.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Artemis.Api.Controllers;

[ApiController]
[Route("account")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class AccountController(ISender sender) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(ApiLoginCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        var code = ApiLoginStatusCodes.GetStatusCode(result.Status);
        if (code == StatusCodes.Status200OK
            && result.Status == ApiLoginStatus.Success && result.Token is not null)
        {
            return Ok(new ApiLoginResponseDto(result.Token.AccessToken));
        }

        var title = result.Status switch
        {
            ApiLoginStatus.Inactive => "Su cuenta se encuentra inactiva. Debe activar su cuenta.",
            ApiLoginStatus.ChannelNotAllowed => "No tiene permisos para iniciar sesión en la API.",
            ApiLoginStatus.LockedOut => "Su cuenta está bloqueada temporalmente.",
            ApiLoginStatus.InvalidCredentials => "Los datos de acceso son inválidos.",
            _ => "No se pudo completar el inicio de sesión."
        };
        return Problem(statusCode: code, title: title);
    }
}

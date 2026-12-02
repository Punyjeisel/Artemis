using Artemis.Application.Enums;

namespace Artemis.Api.Services.Authentication;

public static class ApiLoginStatusCodes
{
    public static int GetStatusCode(ApiLoginStatus status)
    {
        // TODO (estudiante): traducir cada resultado de login a su código HTTP.
        // Un estado desconocido debe conservar el error 500, nunca devolver éxito.
        return StatusCodes.Status500InternalServerError;
    }
}

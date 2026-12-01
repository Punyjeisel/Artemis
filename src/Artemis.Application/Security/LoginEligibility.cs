namespace Artemis.Application.Security;

public static class LoginEligibility
{
    public static bool CanLogin(bool isActive, string? role, LoginChannel channel)
    {
        // TODO (estudiante): rechazar usuarios inactivos y roles no permitidos
        // para el canal indicado. Los canales desconocidos también se rechazan.
        // Esta regla no sustituye la comprobación de contraseña ni [Authorize].
        var rolAd = Roles.Administrador;
        var rolCa = Roles.Cajero;
        var rolCl = Roles.Cliente;
        var rolCo = Roles.Comercio;

        if 
        (
                (((role == rolAd || role == rolCa || role == rolCl) && isActive == true) && channel == LoginChannel.WebApp) 
                || (((role == rolAd || role == rolCo) && isActive == true) && channel == LoginChannel.Api)
        )
        return true;
        else
        return false;
    }
}

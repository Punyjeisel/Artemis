using Artemis.Application.Constants;
using Artemis.Application.Enums;

namespace Artemis.Application.Services.Authentication;

public static class LoginEligibility
{
    public static bool CanLogin(bool isActive, string? role, LoginChannel channel)
    {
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

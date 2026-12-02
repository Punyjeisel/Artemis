using Artemis.Application.DTOs.Authentication;

namespace Artemis.Application.Interface.Authentication;

public interface IWebAuthenticationService
{
    Task<WebLoginResult> SignInAsync(string userName, string password);
    Task SignOutAsync();
}

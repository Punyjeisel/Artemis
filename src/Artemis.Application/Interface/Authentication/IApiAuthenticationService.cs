using Artemis.Application.DTOs.Authentication;

namespace Artemis.Application.Interface.Authentication;

public interface IApiAuthenticationService
{
    Task<ApiLoginResultDto> LoginAsync(string userName, string password);
}

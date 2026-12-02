using Artemis.Application.DTOs.Authentication;

namespace Artemis.Application.Interface.Authentication;

public interface IApiTokenService
{
    ApiTokenDto CreateToken(TokenSubjectDto subject, string sessionVersion);
}

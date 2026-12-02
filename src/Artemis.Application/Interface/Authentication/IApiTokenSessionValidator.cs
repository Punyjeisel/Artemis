using Artemis.Application.DTOs.Authentication;

namespace Artemis.Application.Interface.Authentication;

public interface IApiTokenSessionValidator
{
    Task<bool> IsCurrentAsync(TokenSubjectDto subject, string version);
}

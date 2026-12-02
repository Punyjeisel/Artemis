using Artemis.Application.Constants;
using Artemis.Application.DTOs.Authentication;

namespace Artemis.Application.Services.Authentication;

public static class TokenClaims
{
    public static IReadOnlyDictionary<string, string> Create(TokenSubjectDto subject)
    {
        // TODO (estudiante): devolver las tres entradas de identidad usando
        // las claves de TokenClaimNames y las propiedades de "subject".
        // No incluir contraseñas, claves de firma ni datos bancarios.

        return new Dictionary<string, string>()
        {
            [TokenClaimNames.Subject] = subject.UserId,
            [TokenClaimNames.UserName] = subject.UserName,
            [TokenClaimNames.Role] = subject.Role
        };
    }
}

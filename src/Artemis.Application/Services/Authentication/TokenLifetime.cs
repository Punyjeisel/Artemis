namespace Artemis.Application.Services.Authentication;

public static class TokenLifetime
{
    public static bool IsValid(
        DateTimeOffset issuedAt,
        DateTimeOffset expiresAt,
        DateTimeOffset now)
    {
        // TODO (estudiante): validar el intervalo y decidir si "now" está dentro.
        // La emisión se incluye; la expiración se excluye.
        // Es un ejercicio temporal, no sustituye validar firma, emisor o audiencia JWT.

        if ((now >= issuedAt) && (now < expiresAt))
        return true;
        else
        return false;
    }
}

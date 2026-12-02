namespace Artemis.Application.Services.Authentication;

public static class TokenLifetime
{
    public static bool IsValid(
        DateTimeOffset issuedAt,
        DateTimeOffset expiresAt,
        DateTimeOffset now)
    {
        if ((now >= issuedAt) && (now < expiresAt))
        return true;
        else
        return false;
    }
}

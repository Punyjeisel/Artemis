namespace Artemis.Infrastructure.Options;

public class JwtOptions
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string SigningKey { get; set; } = "";
    public int LifetimeMinutes { get; set; } = 30;

    public byte[] GetSigningKeyBytes()
    {
        if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience)
            || LifetimeMinutes <= 0)
        {
            throw new InvalidOperationException(
                "Configure Jwt:Issuer, Jwt:Audience and a positive Jwt:LifetimeMinutes.");
        }

        byte[] key;
        try
        {
            key = Convert.FromBase64String(SigningKey);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be a Base64-encoded key.");
        }
        if (key.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey requires at least 32 random bytes.");
        }
        return key;
    }
}

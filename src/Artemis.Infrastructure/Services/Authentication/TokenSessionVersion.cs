using System.Security.Cryptography;
using System.Text;

namespace Artemis.Infrastructure.Services.Authentication;

internal static class TokenSessionVersion
{
    public static string FromSecurityStamp(string? stamp)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stamp);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(stamp)));
    }
}

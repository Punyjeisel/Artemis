using Artemis.Application.Constants;
using Artemis.Application.DTOs.Authentication;
using Artemis.Application.Services.Authentication;
using Xunit;

namespace Artemis.UnitTests.Security;

public class TokenClaimsTests
{
    [Theory]
    [InlineData("user-123", "ana", Roles.Administrador)]
    [InlineData("user-987", "tienda", Roles.Comercio)]
    public void Create_maps_exactly_the_three_identity_claims(
        string userId, string userName, string role)
    {
        var claims = TokenClaims.Create(new TokenSubjectDto(userId, userName, role));
        var expected = new Dictionary<string, string>
        {
            [TokenClaimNames.Subject] = userId,
            [TokenClaimNames.UserName] = userName,
            [TokenClaimNames.Role] = role
        };

        Assert.Equal(expected.Count, claims.Count);
        foreach (var pair in expected)
        {
            Assert.True(claims.TryGetValue(pair.Key, out var actual), $"Missing claim: {pair.Key}");
            Assert.Equal(pair.Value, actual);
        }
    }
}

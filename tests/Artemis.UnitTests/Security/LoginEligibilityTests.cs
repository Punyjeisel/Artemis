using Artemis.Application.Constants;
using Artemis.Application.Enums;
using Artemis.Application.Services.Authentication;
using Xunit;

namespace Artemis.UnitTests.Security;

public class LoginEligibilityTests
{
    [Theory]
    [InlineData(true, Roles.Administrador, LoginChannel.WebApp, true)]
    [InlineData(true, Roles.Cajero, LoginChannel.WebApp, true)]
    [InlineData(true, Roles.Cliente, LoginChannel.WebApp, true)]
    [InlineData(true, Roles.Comercio, LoginChannel.WebApp, false)]
    [InlineData(true, Roles.Administrador, LoginChannel.Api, true)]
    [InlineData(true, Roles.Comercio, LoginChannel.Api, true)]
    [InlineData(true, Roles.Cajero, LoginChannel.Api, false)]
    [InlineData(true, Roles.Cliente, LoginChannel.Api, false)]
    [InlineData(false, Roles.Administrador, LoginChannel.WebApp, false)]
    [InlineData(false, Roles.Comercio, LoginChannel.Api, false)]
    [InlineData(true, null, LoginChannel.WebApp, false)]
    [InlineData(true, "Desconocido", LoginChannel.Api, false)]
    [InlineData(true, Roles.Administrador, (LoginChannel)99, false)]
    public void CanLogin_matches_access_rules(
        bool isActive, string? role, LoginChannel channel, bool expected)
    {
        Assert.Equal(expected, LoginEligibility.CanLogin(isActive, role, channel));
    }
}

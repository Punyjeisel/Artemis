using Artemis.Api.Services.Authentication;
using Artemis.Application.Enums;
using Xunit;

namespace Artemis.UnitTests.Security;

public class ApiLoginStatusCodesTests
{
    [Theory]
    [InlineData(ApiLoginStatus.Success, 200)]
    [InlineData(ApiLoginStatus.InvalidCredentials, 401)]
    [InlineData(ApiLoginStatus.Inactive, 401)]
    [InlineData(ApiLoginStatus.ChannelNotAllowed, 403)]
    [InlineData(ApiLoginStatus.LockedOut, 401)]
    [InlineData((ApiLoginStatus)99, 500)]
    public void GetStatusCode_matches_the_login_response_contract(ApiLoginStatus status, int expected)
    {
        Assert.Equal(expected, ApiLoginStatusCodes.GetStatusCode(status));
    }
}

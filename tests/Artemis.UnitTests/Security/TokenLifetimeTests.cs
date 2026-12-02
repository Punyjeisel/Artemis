using Artemis.Application.Services.Authentication;
using Xunit;

namespace Artemis.UnitTests.Security;

public class TokenLifetimeTests
{
    private static readonly DateTimeOffset Origin =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, 30, 15, true)]
    [InlineData(0, 30, 0, true)]
    [InlineData(0, 30, 30, false)]
    [InlineData(0, 30, 31, false)]
    [InlineData(0, 30, -1, false)]
    [InlineData(30, 0, 15, false)]
    [InlineData(0, 0, 0, false)]
    public void IsValid_matches_the_reference_time_window(
        int issuedMinutes, int expiryMinutes, int nowMinutes, bool expected)
    {
        var actual = TokenLifetime.IsValid(
            Origin.AddMinutes(issuedMinutes),
            Origin.AddMinutes(expiryMinutes),
            Origin.AddMinutes(nowMinutes));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Different_offsets_are_compared_as_instants_not_local_clock_values()
    {
        var issuedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.FromHours(-4));
        var expiresAt = issuedAt.AddHours(1);
        var now = new DateTimeOffset(2026, 12, 1, 13, 30, 0, TimeSpan.Zero);

        Assert.True(TokenLifetime.IsValid(issuedAt, expiresAt, now));
    }
}

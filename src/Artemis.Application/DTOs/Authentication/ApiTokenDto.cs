namespace Artemis.Application.DTOs.Authentication;

public record ApiTokenDto(string AccessToken, DateTimeOffset ExpiresAt);

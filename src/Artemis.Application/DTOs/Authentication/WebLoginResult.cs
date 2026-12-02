using Artemis.Application.Enums;

namespace Artemis.Application.DTOs.Authentication;

public record WebLoginResult(WebLoginStatus Status, string? Role = null);

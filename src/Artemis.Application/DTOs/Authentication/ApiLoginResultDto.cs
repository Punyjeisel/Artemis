using Artemis.Application.Enums;

namespace Artemis.Application.DTOs.Authentication;

public record ApiLoginResultDto(ApiLoginStatus Status, ApiTokenDto? Token = null);

using Artemis.Application.DTOs.Authentication;
using MediatR;

namespace Artemis.Application.Commands.Authentication;

// A class, not a positional record: its default ToString must not expose passwords.
public class ApiLoginCommand : IRequest<ApiLoginResultDto>
{
    public string UserName { get; init; } = "";
    public string Password { get; init; } = "";
}

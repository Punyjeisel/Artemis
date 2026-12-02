using Artemis.Application.Commands.Authentication;
using Artemis.Application.DTOs.Authentication;
using Artemis.Application.Interface.Authentication;
using MediatR;

namespace Artemis.Application.Handlers.Authentication;

public class ApiLoginCommandHandler(IApiAuthenticationService authentication)
    : IRequestHandler<ApiLoginCommand, ApiLoginResultDto>
{
    public Task<ApiLoginResultDto> Handle(ApiLoginCommand request, CancellationToken cancellationToken)
        => authentication.LoginAsync(request.UserName, request.Password);
}

using Artemis.Application.Commands.Authentication;
using FluentValidation;

namespace Artemis.Application.Validators.Authentication;

public class ApiLoginCommandValidator : AbstractValidator<ApiLoginCommand>
{
    public ApiLoginCommandValidator()
    {
        RuleFor(command => command.UserName)
            .NotEmpty().WithMessage("El nombre de usuario es requerido.");
        RuleFor(command => command.Password)
            .NotEmpty().WithMessage("La contraseña es requerida.");
    }
}

using Artemis.Application.Behaviors;
using Artemis.Application.Commands.Authentication;
using Artemis.Application.Validators.Authentication;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Artemis.Application.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssemblyContaining<ApiLoginCommand>();
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        services.AddValidatorsFromAssemblyContaining<ApiLoginCommandValidator>();
        return services;
    }
}

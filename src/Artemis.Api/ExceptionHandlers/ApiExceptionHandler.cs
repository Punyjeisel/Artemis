using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace Artemis.Api.ExceptionHandlers;

public class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is ValidationException validation)
        {
            var errors = validation.Errors.GroupBy(error => error.PropertyName)
                .ToDictionary(group => group.Key,
                    group => group.Select(error => error.ErrorMessage).Distinct().ToArray());
            await Results.ValidationProblem(errors).ExecuteAsync(httpContext);
            return true;
        }

        logger.LogError(exception, "Unhandled API request failure.");
        await Results.Problem(
            title: "Ocurrió un error inesperado.",
            statusCode: StatusCodes.Status500InternalServerError).ExecuteAsync(httpContext);
        return true;
    }
}

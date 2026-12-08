using Microsoft.AspNetCore.Diagnostics;
using WeatherChecker.Models;

namespace WeatherChecker.Impl;

internal sealed class WeatherProviderExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<WeatherProviderExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not WeatherProviderException)
        {
            return false;
        }

        logger.LogError(exception, "Weather provider failure");
        httpContext.Response.StatusCode = StatusCodes.Status502BadGateway;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = StatusCodes.Status502BadGateway,
                Title = "Weather provider unavailable",
                Detail = "The upstream weather service could not provide data. Please try again later.",
            },
        });
    }
}

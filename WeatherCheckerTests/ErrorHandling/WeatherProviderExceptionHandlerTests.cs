using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using WeatherChecker.Impl;
using WeatherChecker.Models;

namespace WeatherCheckerTests.ErrorHandling;

public sealed class WeatherProviderExceptionHandlerTests
{
    [Fact]
    public async Task TryHandleAsync_WeatherProviderException_WritesBadGatewayProblemDetails()
    {
        var (handler, httpContext) = CreateHandlerWithContext();

        var handled = await handler.TryHandleAsync(
            httpContext, new WeatherProviderException("Open-Meteo request failed."), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status502BadGateway, httpContext.Response.StatusCode);
        Assert.StartsWith("application/problem+json", httpContext.Response.ContentType);

        var problem = await ReadProblemDetailsAsync(httpContext);
        Assert.Equal(StatusCodes.Status502BadGateway, problem.Status);
        Assert.Equal("Weather provider unavailable", problem.Title);
        Assert.DoesNotContain("Open-Meteo", problem.Detail);
    }

    [Theory]
    [InlineData(typeof(InvalidOperationException))]
    [InlineData(typeof(HttpRequestException))]
    public async Task TryHandleAsync_OtherException_LeavesResponseUntouched(Type exceptionType)
    {
        var (handler, httpContext) = CreateHandlerWithContext();
        var exception = (Exception)Activator.CreateInstance(exceptionType)!;

        var handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        Assert.False(handled);
        Assert.Equal(StatusCodes.Status200OK, httpContext.Response.StatusCode);
        Assert.Equal(0, httpContext.Response.Body.Length);
    }

    private static (WeatherProviderExceptionHandler Handler, HttpContext HttpContext) CreateHandlerWithContext()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails()
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext
        {
            RequestServices = services,
            Response = { Body = new MemoryStream() },
        };

        var handler = new WeatherProviderExceptionHandler(
            services.GetRequiredService<IProblemDetailsService>(),
            NullLogger<WeatherProviderExceptionHandler>.Instance);

        return (handler, httpContext);
    }

    private static async Task<ProblemDetails> ReadProblemDetailsAsync(HttpContext httpContext)
    {
        httpContext.Response.Body.Position = 0;
        return await JsonSerializer.DeserializeAsync<ProblemDetails>(
                httpContext.Response.Body, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException("Response body did not contain problem details.");
    }
}

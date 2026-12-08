using Microsoft.Extensions.Options;
using WeatherChecker.Impl;
using WeatherChecker.Inter;

namespace WeatherChecker.Configuration;

public static class WeatherServiceCollectionExtensions
{
    public static IServiceCollection AddWeatherServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OpenMeteoOptions>()
            .Bind(configuration.GetSection(OpenMeteoOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => options.BaseUrl is { IsAbsoluteUri: true }, "OpenMeteo:BaseUrl must be an absolute URL.")
            .ValidateOnStart();

        services.AddHttpClient<IWeatherService, OpenMeteoWeatherService>((serviceProvider, client) =>
                client.BaseAddress = EnsureTrailingSlash(
                    serviceProvider.GetRequiredService<IOptions<OpenMeteoOptions>>().Value.BaseUrl))
            .AddStandardResilienceHandler();

        services.AddProblemDetails();
        services.AddExceptionHandler<WeatherProviderExceptionHandler>();

        return services;
    }

    private static Uri EnsureTrailingSlash(Uri baseUrl) =>
        baseUrl.AbsoluteUri.EndsWith('/') ? baseUrl : new Uri($"{baseUrl.AbsoluteUri}/");
}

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
            .Validate(options => options.GeocodingBaseUrl is { IsAbsoluteUri: true }, "OpenMeteo:GeocodingBaseUrl must be an absolute URL.")
            .ValidateOnStart();

        services.AddOpenMeteoClient<IWeatherService, OpenMeteoWeatherService>(options => options.BaseUrl);
        services.AddOpenMeteoClient<ILocationSearchService, OpenMeteoLocationSearchService>(options => options.GeocodingBaseUrl);

        services.AddProblemDetails();
        services.AddExceptionHandler<WeatherProviderExceptionHandler>();

        return services;
    }

    private static void AddOpenMeteoClient<TClient, TImplementation>(
        this IServiceCollection services, Func<OpenMeteoOptions, Uri> selectBaseUrl)
        where TClient : class
        where TImplementation : class, TClient =>
        services.AddHttpClient<TClient, TImplementation>((serviceProvider, client) =>
                client.BaseAddress = EnsureTrailingSlash(
                    selectBaseUrl(serviceProvider.GetRequiredService<IOptions<OpenMeteoOptions>>().Value)))
            .AddStandardResilienceHandler();

    private static Uri EnsureTrailingSlash(Uri baseUrl) =>
        baseUrl.AbsoluteUri.EndsWith('/') ? baseUrl : new Uri($"{baseUrl.AbsoluteUri}/");
}

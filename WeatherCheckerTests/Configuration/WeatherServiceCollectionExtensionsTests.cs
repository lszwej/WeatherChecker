using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WeatherChecker.Configuration;
using WeatherChecker.Impl;
using WeatherChecker.Inter;

namespace WeatherCheckerTests.Configuration;

public sealed class WeatherServiceCollectionExtensionsTests
{
    private const string ForecastBaseUrl = "https://api.open-meteo.com/v1/";
    private const string GeocodingBaseUrl = "https://geocoding-api.open-meteo.com/v1/";
    private const string WeatherClientName = nameof(IWeatherService);

    [Fact]
    public void AddWeatherServices_ValidConfiguration_ResolvesOpenMeteoImplementation()
    {
        using var services = BuildServices("https://api.open-meteo.com/v1/");

        var weatherService = services.GetRequiredService<IWeatherService>();

        Assert.IsType<OpenMeteoWeatherService>(weatherService);
        Assert.IsType<OpenMeteoLocationSearchService>(services.GetRequiredService<ILocationSearchService>());
    }

    [Fact]
    public void AddWeatherServices_ValidConfiguration_ConfiguresSeparateGeocodingBaseAddress()
    {
        using var services = BuildServices(ForecastBaseUrl);

        var httpClient = services.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(ILocationSearchService));

        Assert.Equal(new Uri(GeocodingBaseUrl), httpClient.BaseAddress);
    }

    [Theory]
    [InlineData("https://api.open-meteo.com/v1/")]
    [InlineData("https://api.open-meteo.com/v1")]
    public void AddWeatherServices_AnyBaseUrl_ConfiguresClientBaseAddressWithTrailingSlash(string configuredBaseUrl)
    {
        using var services = BuildServices(configuredBaseUrl);

        var httpClient = services.GetRequiredService<IHttpClientFactory>().CreateClient(WeatherClientName);

        Assert.Equal(new Uri("https://api.open-meteo.com/v1/"), httpClient.BaseAddress);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("/v1/")]
    public void AddWeatherServices_MissingOrRelativeBaseUrl_FailsOptionsValidation(string? configuredBaseUrl)
    {
        using var services = BuildServices(configuredBaseUrl);

        Assert.Throws<OptionsValidationException>(
            () => services.GetRequiredService<IOptions<OpenMeteoOptions>>().Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("/v1/")]
    public void AddWeatherServices_MissingOrRelativeGeocodingBaseUrl_FailsOptionsValidation(string? geocodingBaseUrl)
    {
        using var services = BuildServices(ForecastBaseUrl, geocodingBaseUrl);

        Assert.Throws<OptionsValidationException>(
            () => services.GetRequiredService<IOptions<OpenMeteoOptions>>().Value);
    }

    private static ServiceProvider BuildServices(string? baseUrl, string? geocodingBaseUrl = GeocodingBaseUrl)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{OpenMeteoOptions.SectionName}:{nameof(OpenMeteoOptions.BaseUrl)}"] = baseUrl,
                [$"{OpenMeteoOptions.SectionName}:{nameof(OpenMeteoOptions.GeocodingBaseUrl)}"] = geocodingBaseUrl,
            })
            .Build();

        return new ServiceCollection()
            .AddLogging()
            .AddWeatherServices(configuration)
            .BuildServiceProvider();
    }
}

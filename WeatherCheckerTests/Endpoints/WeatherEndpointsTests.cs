using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using WeatherChecker.Inter;
using WeatherChecker.Models;
using WeatherCheckerTests.Impl;

namespace WeatherCheckerTests.Endpoints;

[Collection(WebHostCollection.Name)]
public sealed class WeatherEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GetCurrentWeather_ValidCoordinates_ReturnsWeatherFromService()
    {
        var weatherService = new FakeWeatherService();
        using var client = CreateClient(weatherService);

        var weather = await client.GetFromJsonAsync<CurrentWeather>("/weather/current?latitude=52.23&longitude=21.01");

        Assert.Equal(FakeWeatherService.SampleCurrentWeather, weather);
        Assert.Equal((new GeoCoordinates(52.23, 21.01), (int?)null), Assert.Single(weatherService.ReceivedCalls));
    }

    [Theory]
    [InlineData("latitude=-90&longitude=-180")]
    [InlineData("latitude=90&longitude=180")]
    public async Task GetCurrentWeather_BoundaryCoordinates_AreAccepted(string query)
    {
        using var client = CreateClient(new FakeWeatherService());

        var response = await client.GetAsync($"/weather/current?{query}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetDailyForecast_WithoutDays_UsesSevenDays()
    {
        var weatherService = new FakeWeatherService();
        using var client = CreateClient(weatherService);

        var forecast = await client.GetFromJsonAsync<WeatherForecast>("/weather/forecast?latitude=52.23&longitude=21.01");

        Assert.Equal(FakeWeatherService.SampleForecast.Days, forecast!.Days);
        Assert.Equal(7, Assert.Single(weatherService.ReceivedCalls).Days);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(16)]
    public async Task GetDailyForecast_DaysWithinRange_PassesDaysToService(int days)
    {
        var weatherService = new FakeWeatherService();
        using var client = CreateClient(weatherService);

        var response = await client.GetAsync($"/weather/forecast?latitude=52.23&longitude=21.01&days={days}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(days, Assert.Single(weatherService.ReceivedCalls).Days);
    }

    [Theory]
    [InlineData("/weather/current?latitude=90.01&longitude=21.01", "latitude")]
    [InlineData("/weather/current?latitude=-90.01&longitude=21.01", "latitude")]
    [InlineData("/weather/current?latitude=52.23&longitude=180.5", "longitude")]
    [InlineData("/weather/current?latitude=NaN&longitude=21.01", "latitude")]
    [InlineData("/weather/forecast?latitude=52.23&longitude=21.01&days=0", "days")]
    [InlineData("/weather/forecast?latitude=52.23&longitude=21.01&days=17", "days")]
    public async Task WeatherEndpoints_OutOfRangeParameter_ReturnValidationProblem(string url, string invalidField)
    {
        var weatherService = new FakeWeatherService();
        using var client = CreateClient(weatherService);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Contains(invalidField, problem!.Errors.Keys);
        Assert.Empty(weatherService.ReceivedCalls);
    }

    [Theory]
    [InlineData("/weather/current?longitude=21.01")]
    [InlineData("/weather/current?latitude=abc&longitude=21.01")]
    [InlineData("/weather/forecast?latitude=52.23&longitude=21.01&days=seven")]
    public async Task WeatherEndpoints_MissingOrUnparsableParameter_ReturnBadRequestProblem(string url)
    {
        var weatherService = new FakeWeatherService();
        using var client = CreateClient(weatherService);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Empty(weatherService.ReceivedCalls);
    }

    [Theory]
    [InlineData("/weather/current?latitude=52.23&longitude=21.01")]
    [InlineData("/weather/forecast?latitude=52.23&longitude=21.01")]
    public async Task WeatherEndpoints_ProviderFailure_ReturnBadGatewayProblem(string url)
    {
        using var client = CreateClient(new FakeWeatherService
        {
            ExceptionToThrow = new WeatherProviderException("Open-Meteo request failed."),
        });

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Weather provider unavailable", problem!.Title);
    }

    private HttpClient CreateClient(IWeatherService weatherService) =>
        factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(
                services => services.AddSingleton(weatherService)))
            .CreateClient();
}

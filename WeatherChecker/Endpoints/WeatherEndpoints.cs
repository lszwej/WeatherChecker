using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using WeatherChecker.Inter;
using WeatherChecker.Models;

namespace WeatherChecker.Endpoints;

public static class WeatherEndpoints
{
    private const int DefaultForecastDays = 7;
    private const int MaxForecastDays = 16;

    public static IEndpointRouteBuilder MapWeatherEndpoints(this IEndpointRouteBuilder app)
    {
        var weather = app.MapGroup("/weather")
            .WithTags("Weather")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status502BadGateway);

        weather.MapGet("/current", GetCurrentWeatherAsync).WithName("GetCurrentWeather");
        weather.MapGet("/forecast", GetDailyForecastAsync).WithName("GetDailyForecast");

        return app;
    }

    private static async Task<Ok<CurrentWeather>> GetCurrentWeatherAsync(
        [Range(-90.0, 90.0)] double latitude,
        [Range(-180.0, 180.0)] double longitude,
        IWeatherService weatherService,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await weatherService.GetCurrentWeatherAsync(
            new GeoCoordinates(latitude, longitude), cancellationToken));

    private static async Task<Ok<WeatherForecast>> GetDailyForecastAsync(
        [Range(-90.0, 90.0)] double latitude,
        [Range(-180.0, 180.0)] double longitude,
        IWeatherService weatherService,
        CancellationToken cancellationToken,
        [Range(1, MaxForecastDays)] int days = DefaultForecastDays) =>
        TypedResults.Ok(await weatherService.GetDailyForecastAsync(
            new GeoCoordinates(latitude, longitude), days, cancellationToken));
}

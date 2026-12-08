using System.Collections.Concurrent;
using WeatherChecker.Inter;
using WeatherChecker.Models;

namespace WeatherCheckerTests.Impl;

internal sealed class FakeWeatherService : IWeatherService
{
    private readonly ConcurrentQueue<(GeoCoordinates Location, int? Days)> receivedCalls = new();

    public static readonly CurrentWeather SampleCurrentWeather = new(
        Location: new GeoCoordinates(52.23, 21.01),
        TimeZone: "Europe/Warsaw",
        ObservedAt: new DateTimeOffset(2026, 12, 8, 13, 45, 0, TimeSpan.FromHours(1)),
        TemperatureCelsius: 3.5,
        ApparentTemperatureCelsius: -2.1,
        RelativeHumidityPercent: 83,
        WindSpeedKmh: 24.5,
        Condition: WeatherCondition.FromWmoCode(51));

    public static readonly WeatherForecast SampleForecast = new(
        Location: new GeoCoordinates(52.23, 21.01),
        TimeZone: "Europe/Warsaw",
        Days:
        [
            new DailyForecast(new DateOnly(2026, 12, 8), 0.4, 3.5, 5.3, 26.6, WeatherCondition.FromWmoCode(73)),
        ]);

    public Exception? ExceptionToThrow { get; init; }

    public IReadOnlyCollection<(GeoCoordinates Location, int? Days)> ReceivedCalls => receivedCalls;

    public Task<CurrentWeather> GetCurrentWeatherAsync(GeoCoordinates location, CancellationToken cancellationToken)
    {
        receivedCalls.Enqueue((location, null));
        return ExceptionToThrow is null
            ? Task.FromResult(SampleCurrentWeather)
            : Task.FromException<CurrentWeather>(ExceptionToThrow);
    }

    public Task<WeatherForecast> GetDailyForecastAsync(
        GeoCoordinates location, int days, CancellationToken cancellationToken)
    {
        receivedCalls.Enqueue((location, days));
        return ExceptionToThrow is null
            ? Task.FromResult(SampleForecast)
            : Task.FromException<WeatherForecast>(ExceptionToThrow);
    }
}

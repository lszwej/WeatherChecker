using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using WeatherChecker.Impl;
using WeatherChecker.Models;
using WeatherCheckerTests.Impl;

namespace WeatherCheckerTests.OpenMeteo;

public sealed class OpenMeteoWeatherServiceTests
{
    private static readonly GeoCoordinates Warsaw = new(52.23, 21.01);

    private const string CurrentWeatherJson = """
        {
          "latitude": 52.23009,
          "longitude": 21.017075,
          "timezone": "Europe/Warsaw",
          "utc_offset_seconds": 3600,
          "current": {
            "time": "2026-12-08T13:45",
            "interval": 900,
            "temperature_2m": 3.5,
            "apparent_temperature": -2.1,
            "relative_humidity_2m": 83,
            "wind_speed_10m": 24.5,
            "weather_code": 51
          }
        }
        """;

    private const string DailyForecastJson = """
        {
          "latitude": 52.23009,
          "longitude": 21.017075,
          "timezone": "Europe/Warsaw",
          "daily": {
            "time": ["2026-12-08", "2026-12-09"],
            "weather_code": [73, null],
            "temperature_2m_min": [0.4, -1.5],
            "temperature_2m_max": [3.5, 1.1],
            "precipitation_sum": [5.3, null],
            "wind_speed_10m_max": [26.6, 21.6]
          }
        }
        """;

    [Fact]
    public async Task GetCurrentWeatherAsync_ValidResponse_MapsAllFields()
    {
        var service = CreateService(StubHttpMessageHandler.RespondingWith(CurrentWeatherJson));

        var weather = await service.GetCurrentWeatherAsync(Warsaw, CancellationToken.None);

        var expected = new CurrentWeather(
            Location: new GeoCoordinates(52.23009, 21.017075),
            TimeZone: "Europe/Warsaw",
            ObservedAt: new DateTimeOffset(2026, 12, 8, 13, 45, 0, TimeSpan.FromHours(1)),
            TemperatureCelsius: 3.5,
            ApparentTemperatureCelsius: -2.1,
            RelativeHumidityPercent: 83,
            WindSpeedKmh: 24.5,
            Condition: new WeatherCondition(51, "Słaba mżawka"));
        Assert.Equal(expected, weather);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_NullMeasurements_MapsToNullsAndUnknownCondition()
    {
        const string json = """
            {
              "latitude": 0, "longitude": 0, "timezone": "GMT", "utc_offset_seconds": 0,
              "current": {
                "time": "2026-12-08T12:00",
                "temperature_2m": null, "apparent_temperature": null,
                "relative_humidity_2m": null, "wind_speed_10m": null, "weather_code": null
              }
            }
            """;
        var service = CreateService(StubHttpMessageHandler.RespondingWith(json));

        var weather = await service.GetCurrentWeatherAsync(new GeoCoordinates(0, 0), CancellationToken.None);

        Assert.Null(weather.TemperatureCelsius);
        Assert.Null(weather.ApparentTemperatureCelsius);
        Assert.Null(weather.RelativeHumidityPercent);
        Assert.Null(weather.WindSpeedKmh);
        Assert.Equal(new WeatherCondition(null, "Nieznane"), weather.Condition);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_MissingTimeZone_FallsBackToGmt()
    {
        const string json = """
            { "latitude": 0, "longitude": 0, "utc_offset_seconds": 0, "current": { "time": "2026-12-08T12:00" } }
            """;
        var service = CreateService(StubHttpMessageHandler.RespondingWith(json));

        var weather = await service.GetCurrentWeatherAsync(new GeoCoordinates(0, 0), CancellationToken.None);

        Assert.Equal("GMT", weather.TimeZone);
    }

    [Theory]
    [InlineData("pl-PL")]
    [InlineData("de-DE")]
    [InlineData("en-US")]
    public async Task GetCurrentWeatherAsync_AnyCulture_SendsInvariantCoordinatesQuery(string cultureName)
    {
        var handler = StubHttpMessageHandler.RespondingWith(CurrentWeatherJson);
        var service = CreateService(handler);
        var originalCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            await service.GetCurrentWeatherAsync(new GeoCoordinates(52.23, -21.5), CancellationToken.None);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }

        var requestUri = Assert.Single(handler.ReceivedRequests).RequestUri!;
        Assert.Equal("/v1/forecast", requestUri.AbsolutePath);
        Assert.Contains("latitude=52.23&longitude=-21.5", requestUri.Query);
        Assert.Contains("current=temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m,weather_code", requestUri.Query);
        Assert.Contains("timezone=auto", requestUri.Query);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_MissingCurrentSection_ThrowsWeatherProviderException()
    {
        const string json = """{ "latitude": 0, "longitude": 0, "utc_offset_seconds": 0 }""";
        var service = CreateService(StubHttpMessageHandler.RespondingWith(json));

        var exception = await Assert.ThrowsAsync<WeatherProviderException>(
            () => service.GetCurrentWeatherAsync(Warsaw, CancellationToken.None));

        Assert.Contains("missing current weather data", exception.Message);
    }

    [Fact]
    public async Task GetDailyForecastAsync_ValidResponse_MapsEveryDay()
    {
        var service = CreateService(StubHttpMessageHandler.RespondingWith(DailyForecastJson));

        var forecast = await service.GetDailyForecastAsync(Warsaw, 2, CancellationToken.None);

        Assert.Equal(new GeoCoordinates(52.23009, 21.017075), forecast.Location);
        Assert.Equal("Europe/Warsaw", forecast.TimeZone);
        Assert.Equal(
            [
                new DailyForecast(new DateOnly(2026, 12, 8), 0.4, 3.5, 5.3, 26.6, new WeatherCondition(73, "Umiarkowane opady śniegu")),
                new DailyForecast(new DateOnly(2026, 12, 9), -1.5, 1.1, null, 21.6, new WeatherCondition(null, "Nieznane")),
            ],
            forecast.Days);
    }

    [Fact]
    public async Task GetDailyForecastAsync_SendsRequestedDaysAndDailyVariables()
    {
        var handler = StubHttpMessageHandler.RespondingWith(DailyForecastJson);
        var service = CreateService(handler);

        await service.GetDailyForecastAsync(Warsaw, 2, CancellationToken.None);

        var query = Assert.Single(handler.ReceivedRequests).RequestUri!.Query;
        Assert.Contains("forecast_days=2", query);
        Assert.Contains("daily=weather_code,temperature_2m_min,temperature_2m_max,precipitation_sum,wind_speed_10m_max", query);
    }

    [Fact]
    public async Task GetDailyForecastAsync_EmptyDailyArrays_ReturnsNoDays()
    {
        const string json = """
            {
              "latitude": 0, "longitude": 0, "timezone": "GMT",
              "daily": { "time": [], "weather_code": [], "temperature_2m_min": [], "temperature_2m_max": [],
                         "precipitation_sum": [], "wind_speed_10m_max": [] }
            }
            """;
        var service = CreateService(StubHttpMessageHandler.RespondingWith(json));

        var forecast = await service.GetDailyForecastAsync(Warsaw, 1, CancellationToken.None);

        Assert.Empty(forecast.Days);
    }

    [Theory]
    [InlineData("""{ "latitude": 0, "longitude": 0 }""")]
    [InlineData("""
        { "latitude": 0, "longitude": 0, "daily": { "time": ["2026-12-08"], "weather_code": [1],
          "temperature_2m_min": [1], "temperature_2m_max": [2], "precipitation_sum": [0] } }
        """)]
    [InlineData("""
        { "latitude": 0, "longitude": 0, "daily": { "time": ["2026-12-08", "2026-12-09"], "weather_code": [1],
          "temperature_2m_min": [1, 2], "temperature_2m_max": [2, 3], "precipitation_sum": [0, 0], "wind_speed_10m_max": [5, 6] } }
        """)]
    public async Task GetDailyForecastAsync_IncompleteDailyData_ThrowsWeatherProviderException(string json)
    {
        var service = CreateService(StubHttpMessageHandler.RespondingWith(json));

        var exception = await Assert.ThrowsAsync<WeatherProviderException>(
            () => service.GetDailyForecastAsync(Warsaw, 2, CancellationToken.None));

        Assert.Contains("incomplete daily forecast data", exception.Message);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_ErrorResponseWithReason_ThrowsWithStatusAndReason()
    {
        const string json = """{ "error": true, "reason": "Latitude must be in range of -90 to 90°." }""";
        var service = CreateService(StubHttpMessageHandler.RespondingWith(json, HttpStatusCode.BadRequest));

        var exception = await Assert.ThrowsAsync<WeatherProviderException>(
            () => service.GetCurrentWeatherAsync(Warsaw, CancellationToken.None));

        Assert.Contains("400", exception.Message);
        Assert.Contains("Latitude must be in range of -90 to 90°.", exception.Message);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_ErrorResponseWithoutJson_ThrowsWithStatusCode()
    {
        var service = CreateService(StubHttpMessageHandler.RespondingWith(
            "<html>Bad gateway</html>", HttpStatusCode.ServiceUnavailable, "text/html"));

        var exception = await Assert.ThrowsAsync<WeatherProviderException>(
            () => service.GetCurrentWeatherAsync(Warsaw, CancellationToken.None));

        Assert.Contains("503", exception.Message);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_MalformedJson_WrapsJsonException()
    {
        var service = CreateService(StubHttpMessageHandler.RespondingWith("{ not json"));

        var exception = await Assert.ThrowsAsync<WeatherProviderException>(
            () => service.GetCurrentWeatherAsync(Warsaw, CancellationToken.None));

        Assert.IsAssignableFrom<JsonException>(exception.InnerException);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_NullJsonBody_ThrowsEmptyResponseError()
    {
        var service = CreateService(StubHttpMessageHandler.RespondingWith("null"));

        var exception = await Assert.ThrowsAsync<WeatherProviderException>(
            () => service.GetCurrentWeatherAsync(Warsaw, CancellationToken.None));

        Assert.Contains("empty response", exception.Message);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_NetworkFailure_WrapsHttpRequestException()
    {
        var networkFailure = new HttpRequestException("Connection refused");
        var service = CreateService(StubHttpMessageHandler.Throwing(networkFailure));

        var exception = await Assert.ThrowsAsync<WeatherProviderException>(
            () => service.GetCurrentWeatherAsync(Warsaw, CancellationToken.None));

        Assert.Same(networkFailure, exception.InnerException);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_ProviderTimeout_WrapsAsWeatherProviderException()
    {
        var service = CreateService(StubHttpMessageHandler.Throwing(new TaskCanceledException("Timed out")));

        var exception = await Assert.ThrowsAsync<WeatherProviderException>(
            () => service.GetCurrentWeatherAsync(Warsaw, CancellationToken.None));

        Assert.IsType<TaskCanceledException>(exception.InnerException);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_CallerCancelled_PropagatesCancellation()
    {
        var handler = StubHttpMessageHandler.RespondingWith(CurrentWeatherJson);
        var service = CreateService(handler);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.GetCurrentWeatherAsync(Warsaw, cancellation.Token));
    }

    private static OpenMeteoWeatherService CreateService(StubHttpMessageHandler handler) =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("https://api.open-meteo.com/v1/") },
            NullLogger<OpenMeteoWeatherService>.Instance);
}

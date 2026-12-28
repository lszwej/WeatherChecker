using System.Globalization;
using WeatherChecker.Inter;
using WeatherChecker.Models;

namespace WeatherChecker.Impl;

internal sealed class OpenMeteoWeatherService(HttpClient httpClient, ILogger<OpenMeteoWeatherService> logger)
    : IWeatherService
{
    private const string ForecastPath = "forecast";
    private const string CurrentVariables =
        "temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m,weather_code";
    private const string DailyVariables =
        "weather_code,temperature_2m_min,temperature_2m_max,precipitation_sum,wind_speed_10m_max";

    public async Task<CurrentWeather> GetCurrentWeatherAsync(GeoCoordinates location, CancellationToken cancellationToken)
    {
        var requestUri = BuildForecastUri(location, $"current={CurrentVariables}");
        var response = await httpClient.GetFromOpenMeteoAsync<OpenMeteoCurrentResponse>(requestUri, logger, cancellationToken);

        var current = response.Current
            ?? throw new WeatherProviderException("Open-Meteo response is missing current weather data.");

        var currentWeather = new CurrentWeather(
            Location: new GeoCoordinates(response.Latitude, response.Longitude),
            TimeZone: response.TimeZone ?? "GMT",
            ObservedAt: new DateTimeOffset(current.Time, TimeSpan.FromSeconds(response.UtcOffsetSeconds)),
            TemperatureCelsius: current.Temperature,
            ApparentTemperatureCelsius: current.ApparentTemperature,
            RelativeHumidityPercent: current.RelativeHumidity,
            WindSpeedKmh: current.WindSpeed,
            Condition: WeatherCondition.FromWmoCode(current.WeatherCode));

        logger.LogInformation("Current weather lookup performed");
        return currentWeather;
    }

    public async Task<WeatherForecast> GetDailyForecastAsync(
        GeoCoordinates location, int days, CancellationToken cancellationToken)
    {
        var requestUri = BuildForecastUri(
            location, string.Create(CultureInfo.InvariantCulture, $"daily={DailyVariables}&forecast_days={days}"));
        var response = await httpClient.GetFromOpenMeteoAsync<OpenMeteoDailyResponse>(requestUri, logger, cancellationToken);

        var forecast = new WeatherForecast(
            Location: new GeoCoordinates(response.Latitude, response.Longitude),
            TimeZone: response.TimeZone ?? "GMT",
            Days: MapDailyForecasts(response.Daily));

        logger.LogInformation("Daily forecast lookup performed");
        return forecast;
    }

    private static IReadOnlyList<DailyForecast> MapDailyForecasts(OpenMeteoDailyValues? daily)
    {
        if (daily is not
            {
                Dates: { } dates,
                WeatherCodes: { } codes,
                MinTemperatures: { } minTemperatures,
                MaxTemperatures: { } maxTemperatures,
                PrecipitationSums: { } precipitationSums,
                MaxWindSpeeds: { } maxWindSpeeds,
            }
            || new[] { codes.Count, minTemperatures.Count, maxTemperatures.Count, precipitationSums.Count, maxWindSpeeds.Count }
                .Any(count => count != dates.Count))
        {
            throw new WeatherProviderException("Open-Meteo returned incomplete daily forecast data.");
        }

        return
        [
            .. dates.Select((date, dayIndex) => new DailyForecast(
                Date: date,
                MinTemperatureCelsius: minTemperatures[dayIndex],
                MaxTemperatureCelsius: maxTemperatures[dayIndex],
                PrecipitationSumMm: precipitationSums[dayIndex],
                MaxWindSpeedKmh: maxWindSpeeds[dayIndex],
                Condition: WeatherCondition.FromWmoCode(codes[dayIndex])))
        ];
    }

    private static string BuildForecastUri(GeoCoordinates location, string variablesQuery) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{ForecastPath}?latitude={location.Latitude}&longitude={location.Longitude}&{variablesQuery}&timezone=auto");
}
